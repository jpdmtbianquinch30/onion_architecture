using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OnionArchitecture.Domain.Exceptions;

namespace OnionArchitecture.WebApi.Errors;

// REMPLACE le app.UseExceptionHandler(errorApp => ...) ecrit a la main.
// IExceptionHandler (ASP.NET Core 8+, recommande en .NET 10) produit une
// reponse au format ProblemDetails (RFC 9457), standard et testable.
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Ressource introuvable"),
            ValidationAppException => (StatusCodes.Status400BadRequest, "Requete invalide"),
            OperationCanceledException => (StatusCodes.Status499ClientClosedRequest, "Requete annulee"),
            _ => (StatusCodes.Status500InternalServerError, "Erreur interne du serveur")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Exception non geree sur {Path}", httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning("{Title} sur {Path} : {Message}", title, httpContext.Request.Path, exception.Message);
        }

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = statusCode == StatusCodes.Status500InternalServerError
                ? "Une erreur inattendue est survenue."
                : exception.Message,
            Instance = httpContext.Request.Path
        };

        if (exception is ValidationAppException { Errors.Count: > 0 } validation)
        {
            problemDetails.Extensions["errors"] = validation.Errors;
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });
    }
}
