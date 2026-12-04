namespace OnionArchitecture.Domain.Exceptions;

public class NotFoundException : Exception
{
    public NotFoundException(string name, object key)
        : base($"L'entite \"{name}\" ({key}) est introuvable.")
    {
        EntityName = name;
        Key = key;
    }

    public string EntityName { get; }

    public object Key { get; }
}
