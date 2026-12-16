using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Dhole.Dynamics.Api;

/// <summary>Endpoint-specific OAuth application roles. These are not human Auth scopes.</summary>
public static class GranularMachinePolicies
{
    public static IReadOnlyList<string> Scopes { get; } = Array.AsReadOnly(new string[]
    {
        "dhole.dynamics.m2m.quotes.create",
        "dhole.dynamics.m2m.quotes.view-link",
        "dhole.dynamics.m2m.quotes.view",
        "dhole.dynamics.m2m.legacy-quotes.create",
        "dhole.dynamics.m2m.legacy-quotes.view-link",
        "dhole.dynamics.m2m.legacy-quotes.view",
        "dhole.dynamics.m2m.records.view-detail",
        "dhole.dynamics.m2m.records.view-by-key",
        "dhole.dynamics.m2m.records.search",
        "dhole.dynamics.m2m.saved-queries.execute",
        "dhole.dynamics.m2m.records.create",
        "dhole.dynamics.m2m.records.edit",
        "dhole.dynamics.m2m.records.delete",
        "dhole.dynamics.m2m.records.upsert",
        "dhole.dynamics.m2m.records.batch",
        "dhole.dynamics.m2m.write-operations.view-own",
        "dhole.dynamics.m2m.sync.view-changes",
        "dhole.dynamics.m2m.templates.execute",
        "dhole.dynamics.m2m.dhole-quotes.submit",
        "dhole.dynamics.m2m.dhole-quotes.view-link",
    });

    public static void Register(AuthorizationOptions options)
    {
        foreach (var scope in Scopes)
            options.AddPolicy(scope, p => p.AddAuthenticationSchemes(ServiceRegistration.MachineBearer)
                .RequireAuthenticatedUser()
                .RequireAssertion(c => Allows(c.User, scope)));
    }

    // The named MachineBearer scheme validates the token and replaces connector:issuer.
    // Never accept human roles, delegated scopes, wildcard or old operation roles alone.
    public static bool Allows(ClaimsPrincipal user, string scope) =>
        user.Identity?.IsAuthenticated == true &&
        Scopes.Contains(scope, StringComparer.Ordinal) &&
        !user.HasClaim(c => c.Type is "scp" or "sid" or "session_id" or "impersonation" or "impersonator_id" or "impersonated_by") &&
        !string.IsNullOrWhiteSpace(user.FindFirst("connector:issuer")?.Value) &&
        !string.IsNullOrWhiteSpace(ScopeSecurity.ClientId(user)) &&
        user.Claims.Any(c => (c.Type is "roles" or "role") &&
            string.Equals(c.Value, scope, StringComparison.Ordinal));
}
