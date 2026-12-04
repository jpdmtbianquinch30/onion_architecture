namespace OnionArchitecture.Domain.Exceptions;

public class ValidationAppException : Exception
{
    public ValidationAppException(string message)
        : base(message)
    {
        Errors = new Dictionary<string, string[]>();
    }

    public ValidationAppException(IDictionary<string, string[]> errors)
        : base("Un ou plusieurs champs sont invalides.")
    {
        Errors = errors;
    }

    public IDictionary<string, string[]> Errors { get; }
}
