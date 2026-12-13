using System.Security.Claims;
using Dhole.Dynamics.Api;
using Microsoft.AspNetCore.Authorization;
using Xunit;
namespace Dhole.Dynamics.UnitTests;
public sealed class GranularAdminPolicyTests
{
    private static ClaimsPrincipal Actor(string type, string value, string? scheme = "DholeBearer") => new(new ClaimsIdentity([new Claim(type, value)], scheme));
    [Fact]
    public void Each_scope_is_independent()
    {
        Assert.Equal(64, GranularAdminPolicies.Scopes.Count);
        var options = new AuthorizationOptions();
        GranularAdminPolicies.Register(options, true);
        foreach (var (scope, security) in GranularAdminPolicies.Scopes)
        {
            Assert.Equal(ServiceRegistration.DholeBearer, Assert.Single(options.GetPolicy(scope)!.AuthenticationSchemes));
            Assert.True(GranularAdminPolicies.Allows(Actor("scopes", scope), scope, true, security));
            Assert.False(GranularAdminPolicies.Allows(Actor("scopes", "dynamics.security.admin"), scope, true, security));
            Assert.False(GranularAdminPolicies.Allows(Actor("scopes", scope, null), scope, true, security));
            foreach (var other in GranularAdminPolicies.Scopes.Keys.Where(x => x != scope))
                Assert.False(GranularAdminPolicies.Allows(Actor("scopes", other), scope, true, security));
            Assert.True(GranularAdminPolicies.Allows(Actor("role", "SuperUsuario"), scope, true, security));
            Assert.Equal(!security, GranularAdminPolicies.Allows(Actor("role", "dynamics.admin", "AdminSession"), scope, false, security));
            Assert.True(GranularAdminPolicies.Allows(Actor("role", "dynamics.security.admin", "AdminSession"), scope, false, security));
        }
    }
}
