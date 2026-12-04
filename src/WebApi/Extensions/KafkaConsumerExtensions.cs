using OnionArchitecture.WebApi.BackgroundServices;

namespace OnionArchitecture.WebApi.Extensions;

public static class KafkaConsumerExtensions
{
    public static IServiceCollection AddKafkaConsumers(this IServiceCollection services)
    {
        services.AddHostedService<ProductEventsConsumer>();
        return services;
    }
}
