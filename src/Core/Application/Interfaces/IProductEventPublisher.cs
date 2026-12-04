using OnionArchitecture.Application.Events;

namespace OnionArchitecture.Application.Interfaces;

/// <summary>
/// Port de sortie : la couche Application sait qu'elle publie un evenement,
/// sans savoir que c'est Kafka (l'implementation est dans Infrastructure).
/// </summary>
public interface IProductEventPublisher
{
    Task PublishAsync(ProductEvent productEvent, CancellationToken cancellationToken = default);
}
