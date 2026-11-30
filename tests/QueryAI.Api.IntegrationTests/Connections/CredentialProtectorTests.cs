using Microsoft.Extensions.DependencyInjection;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Application.Abstractions.Security.Interfaces;

namespace QueryAI.Api.IntegrationTests.Connections;

public sealed class CredentialProtectorTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    private const string Password = "Senha-do-banco-çãõ-123";

    private ICredentialProtector Protector => Factory.Services.GetRequiredService<ICredentialProtector>();

    [Fact]
    public void Protected_value_round_trips_and_hides_the_password()
    {
        var connectionId = Guid.CreateVersion7();

        var protectedValue = Protector.Protect(Password, connectionId);

        System.Text.Encoding.UTF8.GetString(protectedValue).ShouldNotContain(Password);
        Protector.TryUnprotect(protectedValue, connectionId, out var password).ShouldBeTrue();
        password.ShouldBe(Password);
    }

    [Fact]
    public void Same_password_produces_different_values()
    {
        var connectionId = Guid.CreateVersion7();

        Protector.Protect(Password, connectionId).ShouldNotBe(Protector.Protect(Password, connectionId));
    }

    [Fact]
    public void Another_connection_cannot_read_the_value()
    {
        var protectedValue = Protector.Protect(Password, Guid.CreateVersion7());

        Protector.TryUnprotect(protectedValue, Guid.CreateVersion7(), out var password).ShouldBeFalse();
        password.ShouldBeEmpty();
    }

    [Fact]
    public void Tampered_or_malformed_values_are_unreadable()
    {
        var connectionId = Guid.CreateVersion7();
        var protectedValue = Protector.Protect(Password, connectionId);
        protectedValue[^1] ^= 0x01;

        Protector.TryUnprotect(protectedValue, connectionId, out _).ShouldBeFalse();
        Protector.TryUnprotect([], connectionId, out _).ShouldBeFalse();
        Protector.TryUnprotect([9, 9, 9], connectionId, out _).ShouldBeFalse();
    }

    [Fact]
    public async Task Another_key_cannot_read_the_value()
    {
        var connectionId = Guid.CreateVersion7();
        var protectedValue = Protector.Protect(Password, connectionId);
        var otherKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        await using var other = new QueryAIWebApplicationFactory(
            await Postgres.CreateDatabaseAsync(),
            new Dictionary<string, string?> { ["QUERYAI_ENCRYPTION_KEY"] = otherKey });

        other.Services.GetRequiredService<ICredentialProtector>()
            .TryUnprotect(protectedValue, connectionId, out _)
            .ShouldBeFalse();
    }
}
