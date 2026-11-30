using Microsoft.Extensions.Logging.Abstractions;
using QueryAI.Application.Connections.Requests;
using QueryAI.Application.Connections.Services;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Application.Tests.Connections;

public sealed class ConnectionTestServiceTests
{
    private const string Password = "Senha-Do-Banco-123";
    private readonly InMemoryDatabaseConnectionRepository _connections = new();
    private readonly FakeCredentialProtector _protector = new();
    private readonly FakeDatabaseProvider _postgres = new(DatabaseKind.PostgreSql);
    private readonly FakeDatabaseProvider _sqlServer = new(DatabaseKind.SqlServer);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ConnectionTestService Service(TimeSpan? timeout = null) =>
        new(_connections, _protector, [_postgres, _sqlServer], NullLogger<ConnectionTestService>.Instance)
        {
            Timeout = timeout ?? TimeSpan.FromSeconds(5),
        };

    private static ConnectionAccessRequest Draft(string? password = Password) => new()
    {
        Kind = DatabaseKind.SqlServer,
        Host = "sql.local",
        Port = 1433,
        Database = "vendas",
        Username = "leitor",
        Password = password,
        UseEncryption = false,
    };

    private DatabaseConnection Saved()
    {
        var access = new ConnectionAccess(DatabaseKind.PostgreSql, "db.local", 5432, "vendas", "leitor", true);
        var connection = DatabaseConnection.Create("Vendas", null, access, DateTimeOffset.UnixEpoch);
        connection.SetPassword(_protector.Protect(Password, connection.Id));
        _connections.Add(connection);
        return connection;
    }

    [Fact]
    public async Task Draft_uses_the_provider_of_the_kind_with_the_informed_password()
    {
        _sqlServer.Status = ConnectionTestStatus.CredentialsRejected;

        var result = await Service().TestDraftAsync(Draft(), Ct);

        result.Value.Status.ShouldBe(ConnectionTestStatus.CredentialsRejected);
        var call = _sqlServer.Calls.ShouldHaveSingleItem();
        call.Password.ShouldBe(Password);
        call.Access.ShouldBe(new ConnectionAccess(DatabaseKind.SqlServer, "sql.local", 1433, "vendas", "leitor", false));
        _postgres.Calls.ShouldBeEmpty();
        _connections.Connections.ShouldBeEmpty();
    }

    [Fact]
    public async Task Draft_requires_the_password()
    {
        var result = await Service().TestDraftAsync(Draft(password: null), Ct);

        result.Error!.FieldErrors!.Keys.ShouldBe(["password"]);
        _sqlServer.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Saved_connection_is_tested_with_the_decrypted_password_and_stored_destination()
    {
        var connection = Saved();

        var result = await Service().TestSavedAsync(connection.Id, Ct);

        result.Value.Status.ShouldBe(ConnectionTestStatus.Succeeded);
        var call = _postgres.Calls.ShouldHaveSingleItem();
        call.Password.ShouldBe(Password);
        call.Access.ShouldBe(connection.Access);
    }

    [Fact]
    public async Task Unreadable_password_never_reaches_the_provider()
    {
        var connection = Saved();
        _protector.Unreadable = true;

        var result = await Service().TestSavedAsync(connection.Id, Ct);

        result.Value.Status.ShouldBe(ConnectionTestStatus.CredentialsUnreadable);
        _postgres.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unknown_connection_is_not_found()
    {
        var result = await Service().TestSavedAsync(Guid.NewGuid(), Ct);

        result.Error!.Code.ShouldBe("connection_not_found");
    }

    [Fact]
    public async Task A_provider_that_does_not_answer_in_time_is_unreachable()
    {
        _sqlServer.NeverAnswers = true;

        var result = await Service(TimeSpan.FromMilliseconds(50)).TestDraftAsync(Draft(), Ct);

        result.Value.Status.ShouldBe(ConnectionTestStatus.Unreachable);
    }

    [Fact]
    public async Task Cancelling_the_request_is_not_reported_as_unreachable()
    {
        _sqlServer.NeverAnswers = true;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Should.ThrowAsync<OperationCanceledException>(
            () => Service().TestDraftAsync(Draft(), cancellation.Token));
    }

    [Fact]
    public void The_default_deadline_is_below_the_15_second_limit()
    {
        var service = new ConnectionTestService(
            _connections, _protector, [_postgres], NullLogger<ConnectionTestService>.Instance);

        service.Timeout.ShouldBe(TimeSpan.FromSeconds(14));
    }
}
