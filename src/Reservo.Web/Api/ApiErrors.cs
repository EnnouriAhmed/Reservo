using System.Net;
using Polly;

namespace Reservo.Web.Api;

/// <summary>Traduction des pannes d'appel API en messages pour l'utilisateur.</summary>
public static class ApiErrors
{
    /// <summary>Exceptions attendues lors d'un appel à l'API (refus, panne, délai dépassé).</summary>
    public static bool IsApiFailure(Exception exception) =>
        exception is HttpRequestException or ExecutionRejectedException;

    public static bool IsUnauthorized(Exception exception) =>
        exception is HttpRequestException { StatusCode: HttpStatusCode.Unauthorized };

    public static string Describe(Exception exception) => exception switch
    {
        HttpRequestException { StatusCode: HttpStatusCode.Unauthorized } =>
            "Votre session a expiré : reconnectez-vous.",
        HttpRequestException { StatusCode: HttpStatusCode.Forbidden } =>
            "Vous n'avez pas les droits nécessaires pour cette action.",
        _ => "Le service de réservation est indisponible. Réessayez dans un instant."
    };
}
