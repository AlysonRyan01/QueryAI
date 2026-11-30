using QueryAI.Domain.Common.Errors;

namespace QueryAI.Domain.Structures.Errors;

public static class StructureErrors
{
    public static readonly Error NotSupported =
        Error.Conflict("structure_not_supported", "A leitura de estrutura está disponível apenas para PostgreSQL.");

    public static readonly Error Changed =
        Error.Conflict("structure_changed", "A estrutura ou a conexão mudou. Recarregue e tente novamente.");

    public static readonly Error ItemNotFound =
        Error.NotFound("structure_item_not_found", "Esse item não existe mais na estrutura.");
}
