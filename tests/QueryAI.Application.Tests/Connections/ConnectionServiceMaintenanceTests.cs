using QueryAI.Application.Abstractions.Persistence.Exceptions;
using QueryAI.Application.Connections.Requests;
using QueryAI.Application.Connections.Services;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.Auditing.Enums;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Application.Tests.Connections;

public sealed class ConnectionServiceMaintenanceTests
{
    private const string OldPassword = "Senha-Antiga-123";
    private const string NewPassword = "Senha-Nova-456";
    private readonly InMemoryDatabaseConnectionRepository _connections = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeCredentialProtector _protector = new();
    private readonly RecordingAuditWriter _audit = new();
    private readonly FakeClock _clock = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ConnectionService Service() =>
        new(_connections, _uow, _protector, _audit, new FakeCurrentUser(), _clock);

    private DatabaseConnection Saved(string name = "Vendas")
    {
        var access = new ConnectionAccess(DatabaseKind.PostgreSql, "db.local", 5432, "vendas", "leitor", true);
        var connection = DatabaseConnection.Create(name, null, access, _clock.UtcNow);
        connection.SetPassword(_protector.Protect(OldPassword, connection.Id));
        _connections.Add(connection);
        return connection;
    }

    private static SaveConnectionRequest Request(string name = "Vendas", string? password = NewPassword) => new()
    {
        Name = name,
        Kind = DatabaseKind.PostgreSql,
        Host = "novo.local",
        Port = 5433,
        Database = "vendas",
        Username = "leitor",
        Password = password,
        UseEncryption = false,
    };

    private string StoredPassword(DatabaseConnection connection)
    {
        _protector.TryUnprotect(connection.PasswordCiphertext, connection.Id, out var password).ShouldBeTrue();
        return password;
    }

    [Fact]
    public async Task Get_returns_the_connection()
    {
        var connection = Saved();

        var result = await Service().GetAsync(connection.Id, Ct);

        result.Value.Name.ShouldBe("Vendas");
    }

    [Fact]
    public async Task Update_changes_data_replaces_the_password_and_audits()
    {
        var connection = Saved();
        _clock.UtcNow = _clock.UtcNow.AddHours(1);

        var result = await Service().UpdateAsync(connection.Id, Request(name: "VENDAS"), Ct);

        result.Value.Name.ShouldBe("VENDAS");
        result.Value.Host.ShouldBe("novo.local");
        result.Value.UpdatedAtUtc.ShouldBe(_clock.UtcNow);
        StoredPassword(connection).ShouldBe(NewPassword);
        var audit = _audit.Events.ShouldHaveSingleItem();
        audit.Type.ShouldBe(SecurityEventType.ConnectionUpdated);
        audit.Details!["connectionName"].ShouldBe("VENDAS");
        _uow.SaveCount.ShouldBe(1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Update_requires_the_password_and_changes_nothing(string? password)
    {
        var connection = Saved();

        var result = await Service().UpdateAsync(connection.Id, Request(password: password), Ct);

        result.Error!.FieldErrors!.Keys.ShouldBe(["password"]);
        connection.Host.ShouldBe("db.local");
        StoredPassword(connection).ShouldBe(OldPassword);
        _uow.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Update_rejects_the_name_of_another_connection()
    {
        var connection = Saved("Vendas");
        Saved("Financeiro");

        var result = await Service().UpdateAsync(connection.Id, Request(name: "financeiro"), Ct);

        result.Error!.Code.ShouldBe("connection_name_taken");
        connection.Name.ShouldBe("Vendas");
    }

    [Fact]
    public async Task Update_maps_a_concurrent_duplicate_to_name_taken()
    {
        var connection = Saved();
        _uow.ThrowOnSave = new DuplicateKeyException("duplicate", new InvalidOperationException());

        var result = await Service().UpdateAsync(connection.Id, Request(), Ct);

        result.Error!.Code.ShouldBe("connection_name_taken");
    }

    [Fact]
    public async Task Delete_removes_the_connection_and_audits()
    {
        var connection = Saved();

        var result = await Service().DeleteAsync(connection.Id, Ct);

        result.IsSuccess.ShouldBeTrue();
        _connections.Connections.ShouldBeEmpty();
        var audit = _audit.Events.ShouldHaveSingleItem();
        audit.Type.ShouldBe(SecurityEventType.ConnectionRemoved);
        audit.Details!["connectionId"].ShouldBe(connection.Id.ToString());
        _uow.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Unknown_connections_are_not_found()
    {
        var id = Guid.NewGuid();

        (await Service().GetAsync(id, Ct)).Error!.Code.ShouldBe("connection_not_found");
        (await Service().UpdateAsync(id, Request(), Ct)).Error!.Code.ShouldBe("connection_not_found");
        (await Service().DeleteAsync(id, Ct)).Error!.Code.ShouldBe("connection_not_found");
        _audit.Events.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_connection_removed_while_saving_is_not_found()
    {
        var connection = Saved();
        _uow.ThrowOnSave = new ConcurrencyConflictException("gone", new InvalidOperationException());

        var update = await Service().UpdateAsync(connection.Id, Request(), Ct);
        _uow.ThrowOnSave = new ConcurrencyConflictException("gone", new InvalidOperationException());
        var delete = await Service().DeleteAsync(connection.Id, Ct);

        update.Error!.Code.ShouldBe("connection_not_found");
        delete.Error!.Code.ShouldBe("connection_not_found");
    }
}
