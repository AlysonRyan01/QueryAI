namespace QueryAI.Domain.Structures.Enums;

public enum StructureReadStatus
{
    Succeeded,
    CredentialsRejected,
    Unreachable,
    CredentialsUnreadable,
    TimedOut,
    TooLarge,
    Failed,
}
