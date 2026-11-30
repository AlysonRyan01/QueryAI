using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using QueryAI.Application.Abstractions.Security.Interfaces;
using QueryAI.Infrastructure.Security.Settings;

namespace QueryAI.Infrastructure.Security.Services;

internal sealed class CredentialProtector(IOptions<CredentialEncryptionSettings> settings) : ICredentialProtector
{
    private const byte FormatVersion = 1;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int TagOffset = 1 + NonceSize;
    private const int HeaderSize = TagOffset + TagSize;

    private readonly byte[] _key = Convert.FromBase64String(settings.Value.Key!);

    public byte[] Protect(string password, Guid connectionId)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        var plaintext = Encoding.UTF8.GetBytes(password);
        var protectedValue = new byte[HeaderSize + plaintext.Length];
        protectedValue[0] = FormatVersion;
        var nonce = protectedValue.AsSpan(1, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(
            nonce,
            plaintext,
            protectedValue.AsSpan(HeaderSize),
            protectedValue.AsSpan(TagOffset, TagSize),
            connectionId.ToByteArray());
        CryptographicOperations.ZeroMemory(plaintext);

        return protectedValue;
    }

    public bool TryUnprotect(byte[] ciphertext, Guid connectionId, out string password)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);
        password = string.Empty;
        if (ciphertext.Length <= HeaderSize || ciphertext[0] != FormatVersion)
        {
            return false;
        }

        var plaintext = new byte[ciphertext.Length - HeaderSize];
        try
        {
            using var aes = new AesGcm(_key, TagSize);
            aes.Decrypt(
                ciphertext.AsSpan(1, NonceSize),
                ciphertext.AsSpan(HeaderSize),
                ciphertext.AsSpan(TagOffset, TagSize),
                plaintext,
                connectionId.ToByteArray());
            password = Encoding.UTF8.GetString(plaintext);
            return true;
        }
        catch (AuthenticationTagMismatchException)
        {
            return false;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }
}
