namespace OnionArchitecture.Application.Interfaces;

/// <summary>
/// Utilisateur connecte (nom de connexion Keycloak). Implemente dans WebApi,
/// pour que Application n'ait pas a connaitre HttpContext.
/// </summary>
public interface ICurrentUser
{
    string? UserName { get; }
}
