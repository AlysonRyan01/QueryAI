using QueryAI.Domain.Common.Errors;

namespace QueryAI.Domain.Querying.Errors;

public static class QueryingErrors
{
    public static readonly Error NotSupported =
        Error.Conflict("querying_not_supported", "A execução de consultas está disponível apenas para PostgreSQL.");
}
