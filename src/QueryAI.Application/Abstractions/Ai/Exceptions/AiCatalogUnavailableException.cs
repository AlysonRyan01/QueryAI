namespace QueryAI.Application.Abstractions.Ai.Exceptions;

public sealed class AiCatalogUnavailableException : Exception
{
    public AiCatalogUnavailableException()
    {
    }

    public AiCatalogUnavailableException(string message)
        : base(message)
    {
    }

    public AiCatalogUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
