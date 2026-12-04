using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using OnionArchitecture.WebApi.Security;

namespace OnionArchitecture.WebApi.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddKeycloakAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        var keycloak = configuration.GetSection("Keycloak");

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = keycloak["Authority"];
                options.Audience = keycloak["Audience"];
                options.RequireHttpsMetadata = keycloak.GetValue("RequireHttpsMetadata", true);
                options.MapInboundClaims = false; // garde les noms bruts : sub, preferred_username...

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    NameClaimType = "preferred_username",
                    RoleClaimType = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    // Jeton present mais invalide (expire, mauvaise audience, signature...)
                    OnAuthenticationFailed = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>().CreateLogger("Auth.Jwt");
                        logger.LogWarning("Jeton rejete pour {Path} : {Reason}",
                            context.Request.Path, context.Exception.Message);
                        return Task.CompletedTask;
                    },
                    // Jeton valide : conversion des roles Keycloak en roles .NET
                    OnTokenValidated = context =>
                    {
                        if (context.Principal?.Identity is ClaimsIdentity identity)
                        {
                            KeycloakRoleMapper.MapRealmRoles(identity);
                        }
                        return Task.CompletedTask;
                    },
                    // Jeton valide mais role insuffisant (403)
                    OnForbidden = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>().CreateLogger("Auth.Jwt");
                        logger.LogWarning("Acces refuse a {Path} pour {UserName}",
                            context.Request.Path, context.HttpContext.User.Identity?.Name);
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.AdminOnly, policy => policy.RequireRole("admin"))
            .AddPolicy(Policies.UserOrAdmin, policy => policy.RequireRole("user", "admin"));

        return services;
    }
}
