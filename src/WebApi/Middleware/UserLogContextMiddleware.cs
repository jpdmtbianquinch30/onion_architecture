using Serilog.Context;

namespace OnionArchitecture.WebApi.Middleware;

/// <summary>
/// A placer apres UseAuthentication : ajoute UserId et UserName
/// a tous les logs applicatifs de la requete.
/// </summary>
public class UserLogContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var user = context.User;

        if (user.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        using (LogContext.PushProperty("UserId", user.FindFirst("sub")?.Value))
        using (LogContext.PushProperty("UserName", user.Identity.Name))
        {
            await next(context);
        }
    }
}
