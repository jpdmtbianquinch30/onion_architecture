using OnionArchitecture.Application.Interfaces;
using OnionArchitecture.WebApi.Security;

namespace OnionArchitecture.WebApi.Extensions;

public static class CurrentUserExtensions
{
    public static IServiceCollection AddCurrentUser(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        return services;
    }
}
