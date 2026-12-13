using Dhole.Dynamics.Api;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Dhole.Dynamics.UnitTests;

public sealed class GranularApiKeyPoliciesTests
{
    [Fact]
    public void GrantsAreIndependentAndDefaultDeny()
    {
        var id = Guid.NewGuid();
        var other = Guid.NewGuid();
        var scopes = GranularApiKeyPolicies.Scopes;
        Assert.Equal(11, scopes.Count);
        Assert.Equal(scopes.Count, scopes.Distinct(StringComparer.Ordinal).Count());
        foreach (var scope in scopes)
        {
            var prefix = scope == GranularApiKeyPolicies.SavedQueryExecute ? "dki1_" : "dkw1_";
            var token = prefix + id.ToString("N") + "_" + new string('A', 43);
            var config = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?> { ["ApiKeyEndpointGrants:" + scope + ":0"] = id.ToString("D") }).Build();
            Assert.True(GranularApiKeyPolicies.Allows(config, scope, token));
            foreach (var denied in scopes.Where(x => x != scope))
                Assert.False(GranularApiKeyPolicies.Allows(config, denied, token));
            Assert.False(GranularApiKeyPolicies.Allows(config, scope, prefix + other.ToString("N") + "_" + new string('A', 43)));
            Assert.False(GranularApiKeyPolicies.Allows(config, scope, null));
            Assert.False(GranularApiKeyPolicies.Allows(config, scope, id.ToString("D")));
            Assert.False(GranularApiKeyPolicies.Allows(config, scope, token + "," + token));
            Assert.False(GranularApiKeyPolicies.Allows(new ConfigurationBuilder().Build(), scope, token));
            var wildcard = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?> { ["ApiKeyEndpointGrants:" + scope + ":0"] = "*" }).Build();
            Assert.False(GranularApiKeyPolicies.Allows(wildcard, scope, token));
            var wrongFamily = (prefix == "dki1_" ? "dkw1_" : "dki1_") + token[5..];
            Assert.False(GranularApiKeyPolicies.Allows(config, scope, wrongFamily));
        }
    }
    [Fact]
    public void JsonConfigurationIsAuthoritativeAndMalformedValuesFailClosed()
    {
        var id = Guid.NewGuid();
        var scope = GranularApiKeyPolicies.QuoteLines;
        var token = "dkw1_" + id.ToString("N") + "_" + new string('A', 43);
        var json = System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, string[]> { [scope] = new[] { id.ToString("D") } });
        var values = new Dictionary<string, string?> {
            ["DYNAMICS_API_KEY_ENDPOINT_GRANTS_JSON"] = json,
            ["ApiKeyEndpointGrants:" + GranularApiKeyPolicies.QuoteTotal + ":0"] = id.ToString("D")
        };
        Assert.True(GranularApiKeyPolicies.Allows(new ConfigurationBuilder().AddInMemoryCollection(values).Build(), scope, token));
        Assert.False(GranularApiKeyPolicies.Allows(new ConfigurationBuilder().AddInMemoryCollection(values).Build(), GranularApiKeyPolicies.QuoteTotal, token));
        values["DYNAMICS_API_KEY_ENDPOINT_GRANTS_JSON"] = "{invalid";
        Assert.False(GranularApiKeyPolicies.Allows(new ConfigurationBuilder().AddInMemoryCollection(values).Build(), GranularApiKeyPolicies.QuoteTotal, token));
    }
}
