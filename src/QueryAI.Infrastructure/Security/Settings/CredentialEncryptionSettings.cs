namespace QueryAI.Infrastructure.Security.Settings;

public sealed class CredentialEncryptionSettings
{
    public const int KeySizeInBytes = 32;

    public string? Key { get; set; }
}
