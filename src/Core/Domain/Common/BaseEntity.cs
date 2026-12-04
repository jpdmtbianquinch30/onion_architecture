namespace OnionArchitecture.Domain.Common;

public abstract class BaseEntity
{
    public int Id { get; set; }

    // UTC obligatoire : Npgsql mappe DateTime -> "timestamp with time zone"
    // et refuse une valeur dont le Kind n'est pas Utc.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public bool IsDeleted { get; set; }
}
