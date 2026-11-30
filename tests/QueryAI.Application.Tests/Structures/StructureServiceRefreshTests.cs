using QueryAI.Application.Abstractions.Databases.Models;
using QueryAI.Application.Abstractions.Persistence.Exceptions;
using QueryAI.Application.Structures.Services;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Application.Tests.Structures;

public sealed class StructureServiceRefreshTests
{
    private readonly InMemoryDatabaseConnectionRepository _connections = new();
    private readonly InMemoryDatabaseStructureRepository _structures = new();
    private readonly FakeSchemaReader _reader = new();
    private readonly FakeCredentialProtector _protector = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly RecordingLogger<StructureService> _logger = new();
    private readonly DatabaseConnection _connection;

    public StructureServiceRefreshTests()
    {
        var access = new ConnectionAccess(DatabaseKind.PostgreSql, "db.local", 5432, "loja", "leitor", false);
        _connection = DatabaseConnection.Create("Loja", null, access, DateTimeOffset.UnixEpoch);
        _connection.SetPassword(_protector.Protect("senha", _connection.Id));
        _connections.Add(_connection);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private StructureService Service() =>
        new(_connections, _structures, [_reader], _protector, _uow, new RecordingAuditWriter(),
            new FakeCurrentUser(), new FakeClock(), _logger);

    [Fact]
    public async Task Refresh_keeps_exclusions_and_summarizes_the_changes()
    {
        await Service().RefreshAsync(_connection.Id, Ct);
        _structures.Objects.Single(o => o.Name == "clientes").SetExclusion(true);
        _structures.Objects.Single(o => o.Name == "pedidos").SetExclusion(true);
        _reader.Result = SchemaReadResult.Success(
        [
            new ObservedObject("loja", "clientes", DatabaseObjectKind.Table, [new ObservedColumn("id", "integer", 1)]),
            new ObservedObject("loja", "cupons", DatabaseObjectKind.Table, [new ObservedColumn("id", "integer", 1)]),
        ]);

        var result = await Service().RefreshAsync(_connection.Id, Ct);

        var summary = result.Value.Summary!;
        summary.AddedObjects.ShouldBe(1);
        summary.RemovedObjects.ShouldBe(1);
        summary.RemovedColumns.ShouldBe(1);
        summary.DiscardedExclusions.ShouldBe(["loja.pedidos"]);
        _structures.Objects.Select(o => o.Name).ShouldBe(["clientes", "cupons"], ignoreOrder: true);
        _structures.Objects.Single(o => o.Name == "clientes").IsExcluded.ShouldBeTrue();
    }

    [Fact]
    public async Task A_failed_refresh_keeps_the_copy_and_the_exclusions()
    {
        await Service().RefreshAsync(_connection.Id, Ct);
        _structures.Objects[0].SetExclusion(true);
        _reader.Result = SchemaReadResult.Failure(StructureReadStatus.Unreachable);

        await Service().RefreshAsync(_connection.Id, Ct);

        _structures.Objects.Count.ShouldBe(2);
        _structures.Objects[0].IsExcluded.ShouldBeTrue();
        _uow.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task A_destination_changed_while_reading_saves_nothing()
    {
        _reader.WhileReading = () => _connection.Update(
            "Loja", null, _connection.Access with { Host = "outro.local" }, DateTimeOffset.UnixEpoch);

        var result = await Service().RefreshAsync(_connection.Id, Ct);

        result.Error!.Code.ShouldBe("structure_changed");
        _structures.Objects.ShouldBeEmpty();
        _uow.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task A_connection_removed_while_reading_is_not_found()
    {
        _reader.WhileReading = () => _connections.Remove(_connection);

        var result = await Service().RefreshAsync(_connection.Id, Ct);

        result.Error!.Code.ShouldBe("connection_not_found");
        _structures.Objects.ShouldBeEmpty();
    }

    [Fact]
    public async Task Every_read_is_logged_even_when_its_result_is_discarded()
    {
        _reader.WhileReading = () => _connections.Remove(_connection);

        await Service().RefreshAsync(_connection.Id, Ct);

        var message = _logger.Messages.ShouldHaveSingleItem();
        message.ShouldContain(_connection.Id.ToString());
        message.ShouldContain("status=Succeeded");
        message.ShouldContain("objects=2");
        message.ShouldContain("columns=3");
    }

    [Fact]
    public async Task A_cancelled_read_is_logged()
    {
        _reader.NeverAnswers = true;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Should.ThrowAsync<OperationCanceledException>(
            () => Service().RefreshAsync(_connection.Id, cancellation.Token));

        var message = _logger.Messages.ShouldHaveSingleItem();
        message.ShouldContain(_connection.Id.ToString());
        message.ShouldContain("cancelled");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_concurrent_refresh_reports_a_changed_structure(bool duplicate)
    {
        _uow.ThrowOnSave = duplicate
            ? new DuplicateKeyException("duplicate", new InvalidOperationException())
            : new ConcurrencyConflictException("gone", new InvalidOperationException());

        var result = await Service().RefreshAsync(_connection.Id, Ct);

        result.Error!.Code.ShouldBe("structure_changed");
    }
}
