using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Reservo.Web.Api;

/// <summary>
/// Résultat d'une commande envoyée à l'API : succès, erreurs de validation par
/// champ (400) ou erreur métier lisible (404, 409). Les erreurs 401, 403 et 5xx
/// sont levées en <see cref="HttpRequestException"/> et traitées par <see cref="ApiErrors"/>.
/// </summary>
public sealed record ApiResult<T>(T? Value, Dictionary<string, string[]>? Errors, string? Problem)
{
    public bool IsSuccess => Errors is null && Problem is null;
}

public abstract class ApiClientBase(HttpClient http, IHttpContextAccessor contexts)
{
    /// <summary>
    /// Ajoute le jeton d'accès de l'utilisateur à cette requête seulement.
    /// Le jeton vient du cookie de la requête SSR courante.
    /// </summary>
    private async Task AuthorizeAsync(HttpRequestMessage request, bool required)
    {
        var context = contexts.HttpContext
            ?? throw new InvalidOperationException("Requête HTTP SSR absente.");
        var token = await context.GetTokenAsync(
            CookieAuthenticationDefaults.AuthenticationScheme, "access_token");

        if (string.IsNullOrWhiteSpace(token))
        {
            if (required)
                throw new HttpRequestException("Jeton absent.", null, HttpStatusCode.Unauthorized);
            return;
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    protected async Task<T> GetAsync<T>(string uri, bool authenticated, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        await AuthorizeAsync(request, required: authenticated);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct)
            ?? throw new InvalidOperationException($"Réponse vide pour {uri}.");
    }

    /// <summary>GET qui renvoie <c>default</c> pour un 404.</summary>
    protected async Task<T?> FindAsync<T>(string uri, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        await AuthorizeAsync(request, required: false);
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return default;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    protected async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string uri, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, uri);
        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType());
        await AuthorizeAsync(request, required: true);

        using var response = await http.SendAsync(request, ct);
        switch (response.StatusCode)
        {
            case HttpStatusCode.BadRequest:
            {
                var problem = await ReadProblemAsync(response, ct);
                return problem.Errors is { Count: > 0 } errors
                    ? new ApiResult<T>(default, errors, null)
                    : new ApiResult<T>(default, null, problem.Detail ?? "Requête invalide.");
            }
            case HttpStatusCode.NotFound:
            case HttpStatusCode.Conflict:
            {
                var problem = await ReadProblemAsync(response, ct);
                return new ApiResult<T>(default, null, problem.Detail ?? problem.Title ?? "Opération impossible.");
            }
        }

        response.EnsureSuccessStatusCode();
        if (response.StatusCode == HttpStatusCode.NoContent)
            return new ApiResult<T>(default, null, null);

        var value = await response.Content.ReadFromJsonAsync<T>(ct)
            ?? throw new InvalidOperationException($"Réponse vide pour {uri}.");
        return new ApiResult<T>(value, null, null);
    }

    private static async Task<ProblemPayload> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemPayload>(ct) ?? new ProblemPayload();
        }
        catch (System.Text.Json.JsonException)
        {
            return new ProblemPayload();
        }
    }

    private sealed class ProblemPayload
    {
        public string? Title { get; set; }
        public string? Detail { get; set; }
        public Dictionary<string, string[]>? Errors { get; set; }
    }
}
