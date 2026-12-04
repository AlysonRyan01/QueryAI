using Microsoft.Extensions.Logging.Abstractions;
using QueryAI.Application.Abstractions.Databases.Models;
using QueryAI.Application.Structures.Services;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Structures.Enums;

namespace QueryAI.Application.Tests.Structures;

public sealed class StructureServiceReadTests
{
    private const string Password = "Senha-Do-Banco-123";
    private readonly InMemoryDatabaseConnectionRepository _connections = new();
    private readonly InMemoryDatabaseStructureRepository _structures = new();
    private readonly FakeSchemaReader _reader = new();
    private readonly FakeCredentialProtector _protector = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeClock _clock = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private StructureService Service(TimeSpan? timeout = null) =>
        new(_connections, _structures, [_reader], _protector, _uow, new RecordingAuditWriter(),
            new FakeCurrentUser(), _clock, NullLogger<StructureService>.Instance)
        {
            Timeout = timeout ?? TimeSpan.FromSeconds(5),
        };

    private DatabaseConnection Saved(DatabaseKind kind = DatabaseKind.PostgreSql)
    {
        var access = new ConnectionAccess(kind, "db.local", 5432, "loja", "leitor", false);
        var connection = DatabaseConnection.Create("Loja", null, access, _clock.UtcNow);
        connection.SetPassword(_protector.Protect(Password, connection.Id));
        _connections.Add(connection);
        return connection;
    }

    [Fact]
    public async Task First_read_stores_the_copy_and_its_date()
    {
        var connection = Saved();

        var result = await Service().RefreshAsync(connection.Id, Ct);

        result.Value.Status.ShouldBe(StructureReadStatus.Succeeded);
        _structures.Objects.Select(o => o.Name).ShouldBe(["clientes", "pedidos"]);
        connection.StructureReadAtUtc.ShouldBe(_clock.UtcNow);
        _uow.SaveCount.ShouldBe(1);
        _reader.Calls.ShouldHaveSingleItem().Password.ShouldBe(Password);
    }

    [Fact]
    public async Task Get_returns_the_copy_without_reading_the_database()
    {
        var connection = Saved();
        await Service().RefreshAsync(connection.Id, Ct);
        _reader.Calls.Clear();

        var result = await Service().GetAsync(connection.Id, Ct);

        result.Value.ReadAtUtc.ShouldBe(_clock.UtcNow);
        result.Value.Outdated.ShouldBeFalse();
        var clientes = result.Value.Objects[0];
        clientes.Schema.ShouldBe("loja");
        clientes.Columns.Select(c => c.Name).ShouldBe(["id", "email"]);
        _reader.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Get_before_any_read_is_empty()
    {
        var connection = Saved();

        var result = await Service().GetAsync(connection.Id, Ct);

        result.Value.ReadAtUtc.ShouldBeNull();
        result.Value.Objects.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(StructureReadStatus.CredentialsRejected)]
    [InlineData(StructureReadStatus.Unreachable)]
    [InlineData(StructureReadStatus.TooLarge)]
    [InlineData(StructureReadStatus.Failed)]
    public async Task A_failed_read_saves_nothing(StructureReadStatus status)
    {
        var connection = Saved();
        _reader.Result = SchemaReadResult.Failure(status);

        var result = await Service().RefreshAsync(connection.Id, Ct);

        result.Value.Status.ShouldBe(status);
        result.Value.Summary.ShouldBeNull();
        _structures.Objects.ShouldBeEmpty();
        connection.StructureReadAtUtc.ShouldBeNull();
        _uow.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task A_read_that_does_not_answer_in_time_times_out()
    {
        var connection = Saved();
        _reader.NeverAnswers = true;

        var result = await Service(TimeSpan.FromMilliseconds(50)).RefreshAsync(connection.Id, Ct);

        result.Value.Status.ShouldBe(StructureReadStatus.TimedOut);
        _uow.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Cancelling_the_request_is_not_reported_as_a_timeout()
    {
        var connection = Saved();
        _reader.NeverAnswers = true;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Should.ThrowAsync<OperationCanceledException>(
            () => Service().RefreshAsync(connection.Id, cancellation.Token));
    }

    [Fact]
    public async Task An_unreadable_password_never_reaches_the_reader()
    {
        var connection = Saved();
        _protector.Unreadable = true;

        var result = await Service().RefreshAsync(connection.Id, Ct);

        result.Value.Status.ShouldBe(StructureReadStatus.CredentialsUnreadable);
        _reader.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unknown_connections_are_not_found()
    {
        var id = Guid.NewGuid();

        (await Service().GetAsync(id, Ct)).Error!.Code.ShouldBe("connection_not_found");
        (await Service().RefreshAsync(id, Ct)).Error!.Code.ShouldBe("connection_not_found");
    }

    [Fact]
    public async Task Connections_without_a_reader_are_not_supported()
    {
        var connection = Saved();
        var service = new StructureService(_connections, _structures, [], _protector, _uow, new RecordingAuditWriter(),
            new FakeCurrentUser(), _clock, NullLogger<StructureService>.Instance);

        (await service.GetAsync(connection.Id, Ct)).Error!.Code.ShouldBe("structure_not_supported");
        (await service.RefreshAsync(connection.Id, Ct)).Error!.Code.ShouldBe("structure_not_supported");
        _reader.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void The_default_time_limit_is_60_seconds() =>
        new StructureService(_connections, _structures, [_reader], _protector, _uow, new RecordingAuditWriter(),
                new FakeCurrentUser(), _clock, NullLogger<StructureService>.Instance)
            .Timeout.ShouldBe(TimeSpan.FromSeconds(60));
}
