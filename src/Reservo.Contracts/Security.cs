namespace Reservo.Contracts;

/// <summary>Rôles de realm Keycloak (claim <c>role</c>).</summary>
public static class AppRoles
{
    public const string Member = "member";
    public const string Manager = "manager";
}

/// <summary>Noms des politiques d'autorisation, partagés par l'API et le front.</summary>
public static class AppPolicies
{
    /// <summary>Tout utilisateur connecté qui peut réserver (membre ou gestionnaire).</summary>
    public const string Member = "Member";

    /// <summary>Gestion du parc de salles et de toutes les réservations.</summary>
    public const string Manager = "Manager";
}
