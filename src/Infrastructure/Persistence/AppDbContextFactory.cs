using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace OnionArchitecture.Infrastructure.Persistence;

// "dotnet ef" utilise CETTE classe au lieu du Program.cs de WebApi des qu'elle
// existe : elle doit donc lire la MEME configuration (appsettings + user-secrets)
// que l'application, sinon les commandes ef et l'appli voient des mots de passe
// differents.
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            // Meme UserSecretsId que dans src/WebApi/WebApi.csproj.
            .AddUserSecrets("onion-architecture-webapi")
            .AddEnvironmentVariables()
            .Build();

        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=onion_db;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
