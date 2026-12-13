using System.Security.Claims;
using Dhole.Dynamics.Api;
using Xunit;
using Microsoft.AspNetCore.Http;

namespace Dhole.Dynamics.UnitTests;

public sealed class RouteCatalogAuthorizationTests
{
    [Theory]
    [InlineData(true, true, true, "dynamics-connector", "dhole-route-discovery", "", true)]
    [InlineData(true, true, true, "dynamics-admin", "dhole-route-discovery", "", true)]
    [InlineData(false, true, true, "dynamics-connector", "dhole-route-discovery", "", false)]
    [InlineData(true, false, true, "dynamics-connector", "dhole-route-discovery", "", false)]
    [InlineData(true, true, false, "dynamics-connector", "dhole-route-discovery", "", false)]
    [InlineData(true, true, true, "auth", "dhole-route-discovery", "", false)]
    [InlineData(true, true, true, "DYNAMICS-CONNECTOR", "dhole-route-discovery", "", false)]
    [InlineData(true, true, true, "dynamics", "dhole-route-discovery", "", false)]
    [InlineData(true, true, true, "dynamics-connector", "other-service", "", false)]
    [InlineData(true, true, true, "dynamics-connector", "", "", false)]
    [InlineData(true, true, true, "dynamics-connector", "dhole-route-discovery", "session_id", false)]
    [InlineData(true, true, true, "dynamics-connector", "dhole-route-discovery", "sid", false)]
    [InlineData(true, true, true, "dynamics-connector", "dhole-route-discovery", "impersonation", false)]
    public void RequiresDedicatedMachineCapability(bool authenticated, bool machine, bool exactScope,
        string target, string source, string extraClaim, bool expected)
    {
        var claims = new List<Claim>
        {
            new("sub", machine ? "31b0f3f4-9187-4667-b85c-b871ce6399ab" : Guid.NewGuid().ToString()),
            new("scope", exactScope ? RouteCatalogAuthorization.Scope : "integrations.thirdparty.manage * dhole.dynamics.internal.*"),
            new("integration_target", target),
            new("integration_source", source)
        };
        if (extraClaim.Length > 0) claims.Add(new(extraClaim, "true"));
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticated ? "jwt" : null)) };
        Assert.Equal(expected, RouteCatalogAuthorization.Allows(http));
    }

    [Fact]
    public void AcceptsMappedSubjectButRejectsConflictingIdentityClaims()
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "31b0f3f4-9187-4667-b85c-b871ce6399ab"),
            new("scp", RouteCatalogAuthorization.Scope),
            new("integration_target", "dynamics-connector"),
            new("integration_source", "dhole-route-discovery")
        };
        var identity = new ClaimsIdentity(claims, "jwt");
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        Assert.True(RouteCatalogAuthorization.Allows(http));
        identity.AddClaim(new Claim("user_id", Guid.NewGuid().ToString()));
        Assert.False(RouteCatalogAuthorization.Allows(http));
    }
}
