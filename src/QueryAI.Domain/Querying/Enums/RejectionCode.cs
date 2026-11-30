namespace QueryAI.Domain.Querying.Enums;

public enum RejectionCode
{
    InvalidSyntax,
    MultipleStatements,
    NotReadOnly,
    UnsupportedConstruct,
    FunctionNotAllowed,
    SchemaRequired,
    ItemNotInStructure,
    ItemBlocked,
    StructureNeverRead,
    StructureOutdated,
    StructureChanged,
    UserCanWrite,
    InternalTable,
}
