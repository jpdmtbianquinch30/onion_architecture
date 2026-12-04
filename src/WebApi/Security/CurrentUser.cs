using OnionArchitecture.Application.Interfaces;

namespace OnionArchitecture.WebApi.Security;

/// <summary>Nom de connexion de l'utilisateur Keycloak de la requete en cours.</summary>
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string? UserName => accessor.HttpContext?.User.Identity?.Name;
}
