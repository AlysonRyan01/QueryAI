namespace QueryAI.Domain.Auditing.Enums;

public enum SecurityEventType
{
    LoginSucceeded,
    LoginFailed,
    AccountLockedOut,
    Logout,
    PasswordChanged,
    AccountCreated,
    AccountCreationRejected,
    AccountReset,
    ConnectionCreated,
    ConnectionUpdated,
    ConnectionRemoved,
    ConnectionScopeChanged,
}
