using QueryAI.Domain.Common.Entities;

namespace QueryAI.Domain.Users.Entities;

public sealed class User : Entity
{
    public const int NameMinLength = 2;
    public const int NameMaxLength = 120;
    public const int EmailMaxLength = 254;
    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private User()
    {
        Name = string.Empty;
        Email = string.Empty;
        NormalizedEmail = string.Empty;
        PasswordHash = string.Empty;
    }

    public string Name { get; private set; }

    public string Email { get; private set; }

    public string NormalizedEmail { get; private set; }

    public string PasswordHash { get; private set; }

    public int FailedLoginCount { get; private set; }

    public DateTimeOffset? LockoutEndUtc { get; private set; }

    public Guid SecurityStamp { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public DateTimeOffset? LastLoginAtUtc { get; private set; }

    public static User Create(string name, string email, string passwordHash, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        return new User
        {
            Name = NormalizeName(name),
            Email = NormalizeEmailForStorage(email),
            NormalizedEmail = NormalizeEmail(email),
            PasswordHash = passwordHash,
            SecurityStamp = Guid.NewGuid(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
    }

    public static string NormalizeEmail(string email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return email.Trim().ToUpperInvariant();
    }

    public bool IsLockedOut(DateTimeOffset now) => LockoutEndUtc is { } end && end > now;

    public TimeSpan LockoutRemaining(DateTimeOffset now) =>
        LockoutEndUtc is { } end && end > now ? end - now : TimeSpan.Zero;

    public bool RegisterFailedLogin(DateTimeOffset now)
    {
        FailedLoginCount++;
        if (FailedLoginCount < MaxFailedLoginAttempts)
        {
            return false;
        }

        LockoutEndUtc = now + LockoutDuration;
        FailedLoginCount = 0;
        UpdatedAtUtc = now;
        return true;
    }

    public void RegisterSuccessfulLogin(DateTimeOffset now)
    {
        FailedLoginCount = 0;
        LockoutEndUtc = null;
        LastLoginAtUtc = now;
    }

    public void UpgradePasswordHash(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        PasswordHash = passwordHash;
    }

    public void ChangePassword(string newPasswordHash, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newPasswordHash);
        PasswordHash = newPasswordHash;
        SecurityStamp = Guid.NewGuid();
        UpdatedAtUtc = now;
    }

    private static string NormalizeName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var trimmed = name.Trim();
        if (trimmed.Length is < NameMinLength or > NameMaxLength)
        {
            throw new ArgumentException(
                $"Name must have between {NameMinLength} and {NameMaxLength} characters.", nameof(name));
        }

        return trimmed;
    }

    private static string NormalizeEmailForStorage(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        var trimmed = email.Trim();
        if (trimmed.Length > EmailMaxLength)
        {
            throw new ArgumentException($"E-mail must have at most {EmailMaxLength} characters.", nameof(email));
        }

        return trimmed;
    }
}
