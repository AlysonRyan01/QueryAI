namespace QueryAI.Application.Abstractions.Security.Interfaces;

public interface ICredentialProtector
{
    byte[] Protect(string password, Guid connectionId);

    bool TryUnprotect(byte[] ciphertext, Guid connectionId, out string password);
}
