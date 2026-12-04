using Serilog.Context;

namespace OnionArchitecture.WebApi.Middleware;

/// <summary>
/// Reprend l'en-tete X-Correlation-Id (ou en genere un) et l'ajoute
/// a tous les logs de la requete.
/// </summary>
public class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[HeaderName].FirstOrDefault()
                            ?? Guid.NewGuid().ToString("N");

        // OnStarting : l'en-tete est ecrit au moment d'envoyer la reponse, donc
        // APRES le gestionnaire d'exceptions (qui vide les en-tetes des erreurs 4xx/5xx).
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}
