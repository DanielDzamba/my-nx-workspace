namespace StatsService.Security;

/// <summary>
/// Names from the Auth0 access token, the same as in java-api (config/SecurityConfig.java), so a
/// user who is an admin there is an admin here too.
/// </summary>
public static class Auth
{
    /// <summary>Auth0 user ID.</summary>
    public const string UserIdClaim = "sub";

    /// <summary>
    /// Custom claim with the user's roles (e.g. <c>["ADMIN"]</c>), added by an Auth0 Post-Login
    /// Action. Auth0 requires custom claims to be namespaced with a URL.
    /// </summary>
    public const string RolesClaim = "https://todo-api/roles";

    public const string AdminRole = "ADMIN";

    /// <summary>Authorization policy: the user has <see cref="AdminRole"/>.</summary>
    public const string AdminPolicy = "Admin";
}
