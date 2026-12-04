using System.Security.Claims;
using System.Text.Json;

namespace OnionArchitecture.WebApi.Security;

/// <summary>
/// Keycloak place les roles du realm dans "realm_access": { "roles": [...] }.
/// Cette classe les convertit en claims ClaimTypes.Role compris par ASP.NET Core.
/// </summary>
public static class KeycloakRoleMapper
{
    public static void MapRealmRoles(ClaimsIdentity identity)
    {
        var realmAccess = identity.FindFirst("realm_access")?.Value;
        if (string.IsNullOrEmpty(realmAccess)) return;

        using var document = JsonDocument.Parse(realmAccess);
        if (!document.RootElement.TryGetProperty("roles", out var roles)) return;

        foreach (var role in roles.EnumerateArray())
        {
            var value = role.GetString();
            if (!string.IsNullOrEmpty(value))
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, value));
            }
        }
    }
}
