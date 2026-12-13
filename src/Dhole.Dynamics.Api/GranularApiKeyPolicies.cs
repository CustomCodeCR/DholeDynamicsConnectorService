using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dhole.Dynamics.Api;

public sealed record KeyCapability(string Scope);

/// <summary>Independent route grants for database-backed API keys; never replaces secret verification.</summary>
public static class GranularApiKeyPolicies
{
    public const string SavedQueryExecute = "dhole.dynamics.apikey.saved-queries.execute";
    public const string TemplateExecute = "dhole.dynamics.apikey.templates.execute";
    public const string TemplateSchema = "dhole.dynamics.apikey.templates.view-schema";
    public const string QuoteTotal = "dhole.dynamics.apikey.quotes.execute-with-total";
    public const string QuoteLines = "dhole.dynamics.apikey.quotes.execute-with-lines";
    public const string QuoteReadiness = "dhole.dynamics.apikey.quotes.view-write-readiness";
    public const string QuoteResult = "dhole.dynamics.apikey.quotes.view-write-result";
    public const string QuoteCurrency = "dhole.dynamics.apikey.quotes.resolve-currency";
    public const string QuoteRecovery = "dhole.dynamics.apikey.quotes.view-recovery-eligibility";
    public const string QuoteLookups = "dhole.dynamics.apikey.quotes.validate-lookups";
    public const string QuoteLegacyLink = "dhole.dynamics.apikey.quotes.view-legacy-link-status";

    public static IReadOnlyList<string> Scopes { get; } = Array.AsReadOnly(new[]
    {
        SavedQueryExecute,
        TemplateExecute,
        TemplateSchema,
        QuoteTotal,
        QuoteLines,
        QuoteReadiness,
        QuoteResult,
        QuoteCurrency,
        QuoteRecovery,
        QuoteLookups,
        QuoteLegacyLink,
    });

    public static bool Allows(IConfiguration configuration, string scope, string? token)
    {
        if (!Scopes.Contains(scope, StringComparer.Ordinal))
            return false;
        Guid id;
        var valid = scope == SavedQueryExecute
            ? SavedQueryApiKeyRepository.TryParseId(token, out id)
            : TemplateApiKeyRepository.TryParseSecret(token, out id);
        if (!valid || id == Guid.Empty)
            return false;

        // Compose passes this authoritative environment value. No fallback on malformed JSON.
        if (configuration["DYNAMICS_API_KEY_ENDPOINT_GRANTS_JSON"] is { Length: > 0 } json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    return false;
                var matches = doc.RootElement.EnumerateObject().Where(p => p.NameEquals(scope)).ToArray();
                return matches.Length == 1 && matches[0].Value.ValueKind == JsonValueKind.Array &&
                    matches[0].Value.EnumerateArray().Any(entry => entry.ValueKind == JsonValueKind.String &&
                        Guid.TryParseExact(entry.GetString(), "D", out var allowed) && allowed == id);
            }
            catch (JsonException) { return false; }
        }

        // Explicit UUID entries only. No wildcard, role, inherited grant or default allow.
        return configuration.GetSection("ApiKeyEndpointGrants:" + scope)
            .GetChildren().Any(entry => Guid.TryParseExact(entry.Value, "D", out var allowed) && allowed == id);
    }

    public static RouteHandlerBuilder RequireKeyCapability(this RouteHandlerBuilder route, string scope)
    {
        if (!Scopes.Contains(scope, StringComparer.Ordinal))
            throw new ArgumentException("Unknown API key capability.", nameof(scope));
        route.WithMetadata(new KeyCapability(scope));
        return route.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var header = http.Request.Headers["X-Dhole-Api-Key"];
            var configuration = http.RequestServices.GetRequiredService<IConfiguration>();
            if (header.Count != 1 || !Allows(configuration, scope, header[0]))
                return ApiProblems.Create(http, 401, "integration_key_invalid", "Invalid or expired integration credential.");
            // The handler MUST still authenticate the secret against the DB hash and enforce
            // expiry, active template, connection, grants and quota. UUIDs alone are not credentials.
            return await next(context);
        });
    }
}
