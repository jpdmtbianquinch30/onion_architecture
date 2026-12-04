using System.Text.Json;
using Confluent.Kafka;
using OnionArchitecture.Application.Events;
using OnionArchitecture.Infrastructure.Messaging;

namespace OnionArchitecture.WebApi.BackgroundServices;

/// <summary>
/// Consommateur Kafka : relit les evenements produit et ecrit une ligne d'audit
/// (logger "Audit.Products") pour chacun. Adaptateur d'entree, comme un controleur,
/// mais declenche par un message au lieu d'une requete HTTP.
/// </summary>
public sealed class ProductEventsConsumer(KafkaOptions options, ILoggerFactory loggerFactory) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger _logger = loggerFactory.CreateLogger<ProductEventsConsumer>();
    private readonly ILogger _audit = loggerFactory.CreateLogger("Audit.Products");

    // Consume() bloque : on le sort du thread de demarrage pour ne pas retarder le demarrage de l'API.
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => ConsumeLoop(stoppingToken), stoppingToken);

    private void ConsumeLoop(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = options.BootstrapServers,
            GroupId = options.ConsumerGroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest, // groupe nouveau : lire depuis le debut du topic
            EnableAutoCommit = false                    // on confirme nous-memes, apres traitement
        };

        using var consumer = new ConsumerBuilder<string, string>(config)
            .SetErrorHandler((_, e) => _logger.LogWarning("Kafka : {Reason}", e.Reason))
            .Build();

        consumer.Subscribe(options.ProductEventsTopic);
        _logger.LogInformation("Consommateur Kafka demarre : topic {Topic}, groupe {GroupId}",
            options.ProductEventsTopic, options.ConsumerGroupId);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string>? result;
                try
                {
                    result = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Erreur de lecture Kafka : {Reason}", ex.Error.Reason);
                    stoppingToken.WaitHandle.WaitOne(TimeSpan.FromSeconds(1)); // evite de boucler a vide
                    continue;
                }

                if (result is null) continue;

                Handle(result);

                // Confirmation APRES le traitement : si l'application plante avant, le message sera relu.
                consumer.Commit(result);
            }
        }
        catch (OperationCanceledException)
        {
            // arret normal de l'application
        }
        finally
        {
            consumer.Close(); // quitte proprement le groupe
            _logger.LogInformation("Consommateur Kafka arrete");
        }
    }

    private void Handle(ConsumeResult<string, string> result)
    {
        try
        {
            var productEvent = JsonSerializer.Deserialize<ProductEvent>(result.Message.Value, JsonOptions);
            if (productEvent is null)
            {
                _logger.LogWarning("Message vide ignore (partition {Partition}, offset {Offset})",
                    result.Partition.Value, result.Offset.Value);
                return;
            }

            _audit.LogInformation(
                "{EventType} : produit {ProductId} ({ProductName}) par {Actor} [partition {Partition}, offset {Offset}]",
                productEvent.EventType, productEvent.ProductId, productEvent.Name,
                productEvent.User ?? "inconnu", result.Partition.Value, result.Offset.Value);
        }
        catch (JsonException ex)
        {
            // Message illisible : on l'ignore pour ne pas bloquer tous les suivants.
            _logger.LogError(ex, "Message illisible ignore (partition {Partition}, offset {Offset})",
                result.Partition.Value, result.Offset.Value);
        }
    }
}
