using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnionArchitecture.Application.Interfaces;
using OnionArchitecture.Domain.Interfaces;
using OnionArchitecture.Infrastructure.Messaging;
using OnionArchitecture.Infrastructure.Persistence;
using OnionArchitecture.Infrastructure.Repositories;

namespace OnionArchitecture.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Chaine de connexion 'DefaultConnection' introuvable.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure(3);
            }));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();

        // --- Kafka (publication des evenements produit) ---
        services.AddSingleton(new KafkaOptions
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:9092",
            ProductEventsTopic = configuration["Kafka:ProductEventsTopic"] ?? "product-events",
            ConsumerGroupId = configuration["Kafka:ConsumerGroupId"] ?? "product-audit-service"
        });
        services.AddSingleton<IProductEventPublisher, KafkaProductEventPublisher>();

        return services;
    }
}
