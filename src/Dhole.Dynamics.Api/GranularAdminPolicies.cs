using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Dhole.Dynamics.Api;

public static class GranularAdminPolicies
{
    public static IReadOnlyDictionary<string, bool> Scopes { get; } = new Dictionary<string, bool>(StringComparer.Ordinal)
    {
        ["dhole.dynamics.connections.view"] = false,
        ["dhole.dynamics.connections.upsert"] = false,
        ["dhole.dynamics.connections.rotate-secret"] = false,
        ["dhole.dynamics.connections.test"] = false,
        ["dhole.dynamics.clients.view"] = true,
        ["dhole.dynamics.grants.view"] = true,
        ["dhole.dynamics.clients.register"] = true,
        ["dhole.dynamics.grants.upsert"] = true,
        ["dhole.dynamics.legacy-connections.view"] = false,
        ["dhole.dynamics.legacy-connections.upsert"] = false,
        ["dhole.dynamics.legacy-connections.rotate-secret"] = false,
        ["dhole.dynamics.console.view-overview"] = false,
        ["dhole.dynamics.console.view-jobs"] = false,
        ["dhole.dynamics.console.view-audit"] = false,
        ["dhole.dynamics.console.view-observations"] = false,
        ["dhole.dynamics.console.view-schedules"] = false,
        ["dhole.dynamics.console.view-diagnostics"] = false,
        ["dhole.dynamics.records.search"] = true,
        ["dhole.dynamics.records.view-detail"] = true,
        ["dhole.dynamics.records.create"] = true,
        ["dhole.dynamics.records.edit"] = true,
        ["dhole.dynamics.records.delete"] = true,
        ["dhole.dynamics.event-automations.view"] = true,
        ["dhole.dynamics.event-automations.upsert"] = true,
        ["dhole.dynamics.event-automations.view-pricing-fields"] = true,
    };
    public static void Register(AuthorizationOptions options, bool dholeMode)
    {
        foreach (var (scope, security) in Scopes)
            options.AddPolicy(scope, p => p.AddAuthenticationSchemes(dholeMode ? ServiceRegistration.DholeBearer : ServiceRegistration.AdminCookie)
                .RequireAuthenticatedUser().RequireAssertion(c => Allows(c.User, scope, dholeMode, security)));
    }
    public static bool Allows(ClaimsPrincipal user, string scope, bool dholeMode, bool security)
        => dholeMode ? ScopeSecurity.IsDholeSuperUser(user) || ScopeSecurity.HasScope(user, scope)
            : ScopeSecurity.HasLegacyAdminRole(user, "dynamics.security.admin") || (!security && ScopeSecurity.HasLegacyAdminRole(user, "dynamics.admin"));
}
