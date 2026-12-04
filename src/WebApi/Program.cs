using Microsoft.EntityFrameworkCore;
using OnionArchitecture.Application;
using OnionArchitecture.Infrastructure;
using OnionArchitecture.Infrastructure.Persistence;
using OnionArchitecture.WebApi.Errors;
using OnionArchitecture.WebApi.Extensions;
using OnionArchitecture.WebApi.Middleware;
using Scalar.AspNetCore;
using Serilog;

// 1) Logger de demarrage : capture les erreurs avant que la configuration soit chargee.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Demarrage de OnionArchitecture.WebApi");

    var builder = WebApplication.CreateBuilder(args);

    // 2) Logger definitif, pilote par appsettings.json (section "Serilog")
    builder.Services.AddSerilog((services, lc) => lc
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // --- Couches internes ---
    builder.Services.AddApplication(builder.Configuration["AutoMapper:LicenseKey"]);
    builder.Services.AddInfrastructure(builder.Configuration);

    // --- Gestion centralisee des erreurs (ProblemDetails / RFC 9457) ---
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    // --- Authentification Keycloak (JwtBearer) + politiques d'autorisation ---
    builder.Services.AddKeycloakAuthentication(builder.Configuration);
    builder.Services.AddCurrentUser();
    builder.Services.AddKafkaConsumers();

    // --- API ---
    builder.Services.AddControllers();

    // --- CORS : autorise le front Angular (ng serve) en developpement ---
    const string AngularCorsPolicy = "AngularClient";
    builder.Services.AddCors(options =>
    {
        options.AddPolicy(AngularCorsPolicy, policy => policy
            .WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders(CorrelationIdMiddleware.HeaderName));
    });

    // OpenAPI natif .NET 10
    builder.Services.AddOpenApi();

    var app = builder.Build();

    // --- Pipeline (ordre important) ---
    // CORS AVANT le gestionnaire d'exceptions : sinon les reponses d'erreur
    // perdent leurs en-tetes CORS et Angular ne les lit pas.
    app.UseCors(AngularCorsPolicy);

    // Identifiant de correlation AVANT le log de requete, pour que la ligne
    // de fin de requete porte aussi la propriete CorrelationId.
    app.UseMiddleware<CorrelationIdMiddleware>();

    // Un seul log par requete (remplace le bruit de Microsoft.AspNetCore).
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate =
            "HTTP {RequestMethod} {RequestPath} => {StatusCode} en {Elapsed:0.0000} ms";
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
            diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.ToString());

            var user = httpContext.User;
            diagnosticContext.Set("IsAuthenticated", user.Identity?.IsAuthenticated ?? false);
            if (user.Identity?.IsAuthenticated == true)
            {
                diagnosticContext.Set("UserId", user.FindFirst("sub")?.Value);
                diagnosticContext.Set("UserName", user.Identity.Name);
                diagnosticContext.Set("ClientId", user.FindFirst("azp")?.Value);
            }
        };
    });

    app.UseExceptionHandler();
    app.UseStatusCodePages();

    app.UseAuthentication();                          // lit le jeton Keycloak
    app.UseMiddleware<UserLogContextMiddleware>();    // UserId / UserName dans les logs
    app.UseAuthorization();                           // roles et politiques

    if (app.Environment.IsDevelopment())
    {
        // Document JSON : /openapi/v1.json
        app.MapOpenApi();

        // Interface interactive : /scalar/v1
        app.MapScalarApiReference();

        // Migrations appliquees au demarrage, en asynchrone.
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    // La redirection HTTPS casserait les requetes CORS (preflight) d'Angular en dev.
    if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }

    app.MapControllers();

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "L'application s'est arretee de maniere inattendue");
}
finally
{
    await Log.CloseAndFlushAsync();
}

// Rend la classe Program accessible aux tests d'integration
// (WebApplicationFactory<Program>).
public partial class Program;
