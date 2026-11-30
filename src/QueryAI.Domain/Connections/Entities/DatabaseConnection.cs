using QueryAI.Domain.Common.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Domain.Connections.Entities;

public sealed class DatabaseConnection : Entity
{
    public const int NameMinLength = 2;
    public const int NameMaxLength = 80;
    public const int DescriptionMaxLength = 500;
    public const int HostMaxLength = 253;
    public const int PortMin = 1;
    public const int PortMax = 65535;
    public const int DatabaseNameMaxLength = 128;
    public const int UsernameMaxLength = 128;
    public const int PasswordMaxLength = 1024;

    private DatabaseConnection()
    {
        Name = string.Empty;
        NormalizedName = string.Empty;
        Host = string.Empty;
        DatabaseName = string.Empty;
        Username = string.Empty;
        PasswordCiphertext = [];
    }

    public string Name { get; private set; }

    public string NormalizedName { get; private set; }

    public string? Description { get; private set; }

    public DatabaseKind Kind { get; private set; }

    public string Host { get; private set; }

    public int Port { get; private set; }

    public string DatabaseName { get; private set; }

    public string Username { get; private set; }

    public byte[] PasswordCiphertext { get; private set; }

    public bool UseEncryption { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public DateTimeOffset? StructureReadAtUtc { get; private set; }

    public bool StructureOutdated { get; private set; }

    public ConnectionAccess Access => new(Kind, Host, Port, DatabaseName, Username, UseEncryption);

    public static DatabaseConnection Create(
        string name, string? description, ConnectionAccess access, DateTimeOffset now)
    {
        var connection = new DatabaseConnection { CreatedAtUtc = now };
        connection.Apply(name, description, access, now);
        return connection;
    }

    public static string NormalizeName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Trim().ToUpperInvariant();
    }

    public static bool IsValidHost(string? host) =>
        host is { Length: > 0 and <= HostMaxLength }
        && host[0] != '-'
        && host.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or ':');

    public void Update(string name, string? description, ConnectionAccess access, DateTimeOffset now)
    {
        var previous = Access;
        Apply(name, description, access, now);

        var destinationChanged = previous with { UseEncryption = Access.UseEncryption } != Access;
        if (destinationChanged && StructureReadAtUtc is not null)
        {
            StructureOutdated = true;
        }
    }

    public void MarkStructureRead(DateTimeOffset now)
    {
        StructureReadAtUtc = now;
        StructureOutdated = false;
    }

    public void SetPassword(byte[] ciphertext)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);
        if (ciphertext.Length == 0)
        {
            throw new ArgumentException("The password ciphertext is required.", nameof(ciphertext));
        }

        PasswordCiphertext = ciphertext;
    }

    private void Apply(string name, string? description, ConnectionAccess access, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(access);

        var trimmedName = name.Trim();
        if (trimmedName.Length is < NameMinLength or > NameMaxLength)
        {
            throw new ArgumentException(
                $"Name must have between {NameMinLength} and {NameMaxLength} characters.", nameof(name));
        }

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription?.Length > DescriptionMaxLength)
        {
            throw new ArgumentException(
                $"Description must have at most {DescriptionMaxLength} characters.", nameof(description));
        }

        if (!Enum.IsDefined(access.Kind))
        {
            throw new ArgumentException("Unknown database kind.", nameof(access));
        }

        if (!IsValidHost(access.Host))
        {
            throw new ArgumentException("Invalid host.", nameof(access));
        }

        if (access.Port is < PortMin or > PortMax)
        {
            throw new ArgumentException($"Port must be between {PortMin} and {PortMax}.", nameof(access));
        }

        RequireText(access.Database, DatabaseNameMaxLength, "Database");
        RequireText(access.Username, UsernameMaxLength, "Username");

        Name = trimmedName;
        NormalizedName = NormalizeName(trimmedName);
        Description = trimmedDescription;
        Kind = access.Kind;
        Host = access.Host;
        Port = access.Port;
        DatabaseName = access.Database;
        Username = access.Username;
        UseEncryption = access.UseEncryption;
        UpdatedAtUtc = now;
    }

    private static void RequireText(string value, int maxLength, string field)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength)
        {
            throw new ArgumentException($"{field} is required and must have at most {maxLength} characters.", field);
        }
    }
}
