using System.Security.Claims;
using Dhole.Dynamics.Api;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace Dhole.Dynamics.UnitTests;

public sealed class GranularMachinePoliciesTests
{
    private static ClaimsPrincipal Machine(params Claim[] claims) => new(new ClaimsIdentity(
        new[] { new Claim("connector:issuer", "https://issuer.example"), new Claim("azp", "machine-client") }.Concat(claims), "test"));

    [Fact]
    public void EveryEndpointHasIndependentMachinePolicy()
    {
        var scopes = GranularMachinePolicies.Scopes;
        Assert.Equal(20, scopes.Count);
        Assert.Equal(scopes.Count, scopes.Distinct(StringComparer.Ordinal).Count());
        var options = new AuthorizationOptions();
        GranularMachinePolicies.Register(options);
        foreach (var scope in scopes)
        {
            var policy = options.GetPolicy(scope);
            Assert.NotNull(policy);
            Assert.Equal(ServiceRegistration.MachineBearer, Assert.Single(policy!.AuthenticationSchemes));
            var actor = Machine(new Claim("roles", scope));
            Assert.True(GranularMachinePolicies.Allows(actor, scope));
            foreach (var other in scopes.Where(x => x != scope))
                Assert.False(GranularMachinePolicies.Allows(actor, other));
            Assert.False(GranularMachinePolicies.Allows(Machine(new Claim("roles", "dhole.dynamics.m2m.*")), scope));
            Assert.False(GranularMachinePolicies.Allows(Machine(new Claim("roles", "dynamics.records.read")), scope));
            Assert.False(GranularMachinePolicies.Allows(Machine(new Claim("roles", "dynamics.security.admin")), scope));
            Assert.False(GranularMachinePolicies.Allows(Machine(new Claim("scopes", scope)), scope));
            Assert.False(GranularMachinePolicies.Allows(Machine(new Claim("roles", scope), new Claim("scp", scope)), scope));
            Assert.False(GranularMachinePolicies.Allows(Machine(new Claim("roles", scope), new Claim("session_id", "human")), scope));
            Assert.False(GranularMachinePolicies.Allows(new ClaimsPrincipal(new ClaimsIdentity([new Claim("roles", scope)], "test")), scope));
            Assert.False(GranularMachinePolicies.Allows(new ClaimsPrincipal(new ClaimsIdentity()), scope));
        }
    }
}
