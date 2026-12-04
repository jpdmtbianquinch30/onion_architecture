using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using OnionArchitecture.Application.Events;
using OnionArchitecture.Application.Interfaces;

namespace OnionArchitecture.Infrastructure.Messaging;

/// <summary>
/// Publie les evenements produit sur Kafka. Enregistre en singleton :
/// le producteur Kafka est thread-safe et coute cher a creer.
/// </summary>
public sealed class KafkaProductEventPublisher : IProductEventPublisher, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IProducer<string, string> _producer;
    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaProductEventPublisher> _logger;

    public KafkaProductEventPublisher(KafkaOptions options, ILogger<KafkaProductEventPublisher> logger)
    {
        _options = options;
        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = options.BootstrapServers,
            Acks = Acks.All,          // attend la confirmation du broker
            MessageTimeoutMs = 5000   // echoue vite si Kafka est arrete (defaut : 5 minutes)
        };

        // La connexion au broker n'est ouverte qu'au premier envoi : l'API demarre meme si Kafka est eteint.
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishAsync(ProductEvent productEvent, CancellationToken cancellationToken = default)
    {
        var message = new Message<string, string>
        {
            // Cle = id du produit : tous les evenements d'un meme produit vont dans la meme
            // partition, donc ils sont lus dans l'ordre.
            Key = productEvent.ProductId.ToString(),
            Value = JsonSerializer.Serialize(productEvent, JsonOptions),
            Headers = new Headers { { "event-type", Encoding.UTF8.GetBytes(productEvent.EventType) } }
        };

        try
        {
            var result = await _producer.ProduceAsync(_options.ProductEventsTopic, message, cancellationToken);

            _logger.LogInformation(
                "Evenement {EventType} publie pour le produit {ProductId} (partition {Partition}, offset {Offset})",
                productEvent.EventType, productEvent.ProductId, result.Partition.Value, result.Offset.Value);
        }
        catch (ProduceException<string, string> ex)
        {
            // Kafka est un plus : une panne de Kafka ne doit pas faire echouer le CRUD.
            _logger.LogError(ex, "Echec de publication de {EventType} pour le produit {ProductId} : {Reason}",
                productEvent.EventType, productEvent.ProductId, ex.Error.Reason);
        }
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
