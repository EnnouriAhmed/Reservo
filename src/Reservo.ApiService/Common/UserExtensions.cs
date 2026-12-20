using System.Security.Claims;
using Reservo.Contracts;

namespace Reservo.ApiService.Common;

public static class UserExtensions
{
    /// <summary>Nom d'utilisateur Keycloak (NameClaimType = preferred_username).</summary>
    public static string GetUsername(this ClaimsPrincipal user) =>
        user.Identity?.Name is { Length: > 0 } name
            ? name
            : throw new InvalidOperationException("Claim preferred_username absente du jeton.");

    public static bool IsManager(this ClaimsPrincipal user) => user.IsInRole(AppRoles.Manager);
}
