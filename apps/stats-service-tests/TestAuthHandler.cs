using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StatsService.Security;

namespace StatsService.Tests;

/// <summary>
/// Login for the tests: the request names its user and roles in headers instead of carrying an
/// Auth0 token. The app sees the same claims as from a real token ("sub", the roles claim), so its
/// own authorization (fallback policy, admin policy) is what gets tested.
/// Spring equivalent: <c>with(jwt().authorities(...))</c> in MockMvc tests.
/// </summary>
public class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";

    public const string UserHeader = "X-Test-User";

    public const string RolesHeader = "X-Test-Roles";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(UserHeader, out var userId))
        {
            // No user: like a request without a token
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim> { new(Auth.UserIdClaim, userId.ToString()) };
        claims.AddRange(Request.Headers[RolesHeader].Select(role => new Claim(Auth.RolesClaim, role!)));
        var identity = new ClaimsIdentity(claims, SchemeName, Auth.UserIdClaim, Auth.RolesClaim);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}

public static class TestUsers
{
    public const string Alice = "auth0|alice";

    public const string Bob = "auth0|bob";

    /// <summary>A client that calls the API as the given user.</summary>
    public static HttpClient CreateClientAs(this StatsServiceFixture app, string userId, params string[] roles)
    {
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, userId);
        foreach (var role in roles)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, role);
        }
        return client;
    }
}
