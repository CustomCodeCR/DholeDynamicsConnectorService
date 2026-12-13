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
        ["dhole.dynamics.metadata.view"] = false,
        ["dhole.dynamics.metadata.view-diff"] = false,
        ["dhole.dynamics.metadata.view-policies"] = false,
        ["dhole.dynamics.metadata.refresh"] = false,
        ["dhole.dynamics.metadata.view-choices"] = true,
        ["dhole.dynamics.metadata.refresh-alternate-keys"] = true,
        ["dhole.dynamics.metadata.create-alternate-key"] = true,
        ["dhole.dynamics.metadata.set-entity-enabled"] = false,
        ["dhole.dynamics.metadata.edit-field-policy"] = false,
        ["dhole.dynamics.metadata.bulk-enable-fields"] = true,
        ["dhole.dynamics.metadata.prepare-quote-integration"] = true,
        ["dhole.dynamics.metadata.view-schedule"] = false,
        ["dhole.dynamics.metadata.edit-schedule"] = false,
        ["dhole.dynamics.templates.view"] = false,
        ["dhole.dynamics.templates.view-detail"] = false,
        ["dhole.dynamics.templates.create-version"] = false,
        ["dhole.dynamics.templates.preview-version"] = false,
        ["dhole.dynamics.templates.activate"] = false,
        ["dhole.dynamics.templates.export"] = false,
        ["dhole.dynamics.templates.import"] = false,
        ["dhole.dynamics.references.view"] = false,
        ["dhole.dynamics.references.upsert"] = true,
        ["dhole.dynamics.allowed-actions.view"] = true,
        ["dhole.dynamics.allowed-actions.upsert"] = true,
        ["dhole.dynamics.allowed-actions.set-enabled"] = true,
        ["dhole.dynamics.jobs.view"] = false,
        ["dhole.dynamics.jobs.view-detail"] = false,
        ["dhole.dynamics.jobs.view-realtime"] = true,
        ["dhole.dynamics.sync.view"] = false,
        ["dhole.dynamics.sync.view-checkpoints"] = false,
        ["dhole.dynamics.jobs.view-stats"] = false,
        ["dhole.dynamics.job-alerts.view"] = false,
        ["dhole.dynamics.jobs.enqueue"] = true,
        ["dhole.dynamics.jobs.replay"] = true,
        ["dhole.dynamics.sync.edit"] = true,
        ["dhole.dynamics.job-retention.edit"] = true,
        ["dhole.dynamics.job-alerts.acknowledge"] = true,
        ["dhole.dynamics.job-retention.view"] = false,
        ["dhole.dynamics.job-audit.export"] = true,
        ["dhole.dynamics.saved-queries.view"] = false,
        ["dhole.dynamics.saved-queries.upsert"] = false,
        ["dhole.dynamics.saved-queries.set-enabled"] = false,
        ["dhole.dynamics.integration-keys.view"] = true,
        ["dhole.dynamics.integration-keys.create"] = true,
        ["dhole.dynamics.integration-keys.edit-access"] = true,
        ["dhole.dynamics.integration-keys.revoke"] = true,
        ["dhole.dynamics.crud-keys.view"] = true,
        ["dhole.dynamics.crud-keys.create"] = true,
        ["dhole.dynamics.crud-keys.rebind"] = true,
        ["dhole.dynamics.crud-keys.revoke"] = true,
        ["dhole.dynamics.legacy-migration.view-inventory"] = false,
        ["dhole.dynamics.legacy-migration.view-preview"] = false,
        ["dhole.dynamics.legacy-migration.view-history"] = false,
        ["dhole.dynamics.legacy-migration.import"] = true,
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
