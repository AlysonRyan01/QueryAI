using System.Text;
using QueryAI.Application.Abstractions.Security.Interfaces;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class FakeCredentialProtector : ICredentialProtector
{
    public bool Unreadable { get; set; }

    public byte[] Protect(string password, Guid connectionId) =>
        Encoding.UTF8.GetBytes($"protected|{connectionId}|{password}");

    public bool TryUnprotect(byte[] ciphertext, Guid connectionId, out string password)
    {
        var prefix = $"protected|{connectionId}|";
        var value = Encoding.UTF8.GetString(ciphertext);
        var readable = !Unreadable && value.StartsWith(prefix, StringComparison.Ordinal);
        password = readable ? value[prefix.Length..] : string.Empty;
        return readable;
    }
}
