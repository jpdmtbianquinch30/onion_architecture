namespace OnionArchitecture.Infrastructure.Messaging;

/// <summary>Reglages Kafka (section "Kafka" de appsettings.json, valeurs par defaut en dev).</summary>
public sealed class KafkaOptions
{
    public string BootstrapServers { get; init; } = "localhost:9092";
    public string ProductEventsTopic { get; init; } = "product-events";
    public string ConsumerGroupId { get; init; } = "product-audit-service";
}
