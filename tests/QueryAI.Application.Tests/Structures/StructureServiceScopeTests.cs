using Microsoft.Extensions.Logging.Abstractions;
using QueryAI.Application.Abstractions.Persistence.Exceptions;
using QueryAI.Application.Structures.Requests;
using QueryAI.Application.Structures.Services;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.Auditing.Enums;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Application.Tests.Structures;

public sealed class StructureServiceScopeTests
{
    private readonly InMemoryDatabaseConnectionRepository _connections = new();
    private readonly InMemoryDatabaseStructureRepository _structures = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly RecordingAuditWriter _audit = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly DatabaseConnection _connection;
    private readonly DatabaseObject _object;

    public StructureServiceScopeTests()
    {
        var access = new ConnectionAccess(DatabaseKind.PostgreSql, "db.local", 5432, "loja", "leitor", false);
        _connection = DatabaseConnection.Create("Loja", null, access, DateTimeOffset.UnixEpoch);
        _connections.Add(_connection);
        _object = DatabaseObject.Create(
            _connection.Id,
            new ObservedObject("loja", "clientes", DatabaseObjectKind.Table, [new ObservedColumn("email", "text", 1)]));
        _structures.Objects.Add(_object);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private StructureService Service() =>
        new(_connections, _structures, [new FakeSchemaReader()], new FakeCredentialProtector(), _uow, _audit,
            _currentUser, new FakeClock(), NullLogger<StructureService>.Instance);

    [Fact]
    public async Task Blocking_and_allowing_an_object_is_saved_and_audited()
    {
        var blocked = await Service().SetObjectExclusionAsync(_connection.Id, _object.Id, new ExclusionRequest(true), Ct);

        blocked.IsSuccess.ShouldBeTrue();
        _object.IsExcluded.ShouldBeTrue();
        _object.Columns[0].IsExcluded.ShouldBeFalse();
        var audit = _audit.Events.ShouldHaveSingleItem();
        audit.Type.ShouldBe(SecurityEventType.ConnectionScopeChanged);
        audit.Actor.ShouldBe(_currentUser.UserId);
        audit.Details!["connectionId"].ShouldBe(_connection.Id.ToString());
        audit.Details["connectionName"].ShouldBe("Loja");
        audit.Details["item"].ShouldBe("loja.clientes");
        audit.Details["isExcluded"].ShouldBe("true");
        _uow.SaveCount.ShouldBe(1);

        await Service().SetObjectExclusionAsync(_connection.Id, _object.Id, new ExclusionRequest(false), Ct);

        _object.IsExcluded.ShouldBeFalse();
        _audit.Events[^1].Details!["isExcluded"].ShouldBe("false");
    }

    [Fact]
    public async Task A_column_is_blocked_on_its_own()
    {
        var column = _object.Columns[0];

        var result = await Service().SetColumnExclusionAsync(_connection.Id, column.Id, new ExclusionRequest(true), Ct);

        result.IsSuccess.ShouldBeTrue();
        column.IsExcluded.ShouldBeTrue();
        _object.IsExcluded.ShouldBeFalse();
        _audit.Events.ShouldHaveSingleItem().Details!["item"].ShouldBe("loja.clientes.email");
    }

    [Fact]
    public async Task Repeating_the_same_value_saves_and_audits_nothing()
    {
        var result = await Service().SetObjectExclusionAsync(_connection.Id, _object.Id, new ExclusionRequest(false), Ct);

        result.IsSuccess.ShouldBeTrue();
        _audit.Events.ShouldBeEmpty();
        _uow.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task The_value_is_required()
    {
        var result = await Service().SetObjectExclusionAsync(_connection.Id, _object.Id, new ExclusionRequest(null), Ct);

        result.Error!.Code.ShouldBe("validation_failed");
        result.Error.FieldErrors!.Keys.ShouldBe(["isExcluded"]);
    }

    [Fact]
    public async Task Unknown_items_and_items_of_another_connection_are_not_found()
    {
        var other = DatabaseConnection.Create("Outra", null, _connection.Access, DateTimeOffset.UnixEpoch);
        _connections.Add(other);

        var unknownObject = await Service().SetObjectExclusionAsync(_connection.Id, Guid.NewGuid(), new ExclusionRequest(true), Ct);
        var unknownColumn = await Service().SetColumnExclusionAsync(_connection.Id, Guid.NewGuid(), new ExclusionRequest(true), Ct);
        var foreignObject = await Service().SetObjectExclusionAsync(other.Id, _object.Id, new ExclusionRequest(true), Ct);
        var foreignColumn = await Service().SetColumnExclusionAsync(other.Id, _object.Columns[0].Id, new ExclusionRequest(true), Ct);

        foreach (var result in new[] { unknownObject, unknownColumn, foreignObject, foreignColumn })
        {
            result.Error!.Code.ShouldBe("structure_item_not_found");
        }

        _object.IsExcluded.ShouldBeFalse();
    }

    [Fact]
    public async Task An_item_removed_while_saving_reports_a_changed_structure()
    {
        _uow.ThrowOnSave = new ConcurrencyConflictException("gone", new InvalidOperationException());

        var result = await Service().SetObjectExclusionAsync(_connection.Id, _object.Id, new ExclusionRequest(true), Ct);

        result.Error!.Code.ShouldBe("structure_changed");
    }

    [Fact]
    public async Task Unknown_connections_are_not_found()
    {
        var result = await Service().SetObjectExclusionAsync(Guid.NewGuid(), _object.Id, new ExclusionRequest(true), Ct);

        result.Error!.Code.ShouldBe("connection_not_found");
    }
}
