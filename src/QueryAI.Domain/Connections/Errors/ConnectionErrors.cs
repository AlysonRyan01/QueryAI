using QueryAI.Domain.Common.Errors;

namespace QueryAI.Domain.Connections.Errors;

public static class ConnectionErrors
{
    public static readonly Error NotFound =
        Error.NotFound("connection_not_found", "A conexão não existe mais.");

    public static readonly Error NameTaken =
        Error.Conflict("connection_name_taken", "Já existe uma conexão com esse nome.");
}
