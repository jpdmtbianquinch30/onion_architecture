namespace OnionArchitecture.Application.Events;

/// <summary>Types d'evenements publies sur le topic Kafka "product-events".</summary>
public static class ProductEventTypes
{
    public const string Created = "ProductCreated";
    public const string Updated = "ProductUpdated";
    public const string Deleted = "ProductDeleted";
}

/// <summary>
/// Evenement metier publie quand un produit est cree, modifie ou supprime.
/// Ce contrat est partage par le producteur (API) et le consommateur.
/// </summary>
public sealed record ProductEvent(
    Guid EventId,
    string EventType,
    int ProductId,
    string? Name,
    decimal Price,
    int Stock,
    int CategoryId,
    string? User,
    DateTime OccurredAtUtc)
{
    public static ProductEvent Of(
        string eventType, int productId, string? name, decimal price,
        int stock, int categoryId, string? user) =>
        new(Guid.NewGuid(), eventType, productId, name, price, stock, categoryId, user, DateTime.UtcNow);
}
