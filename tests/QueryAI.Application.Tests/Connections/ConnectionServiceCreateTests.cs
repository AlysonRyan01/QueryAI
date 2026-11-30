using QueryAI.Application.Abstractions.Persistence.Exceptions;
using QueryAI.Application.Connections.Requests;
using QueryAI.Application.Connections.Services;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.Auditing.Enums;
using QueryAI.Domain.Connections.Enums;

namespace QueryAI.Application.Tests.Connections;

public sealed class ConnectionServiceCreateTests
{
    private const string Password = "Senha-Do-Banco-123";
    private readonly InMemoryDatabaseConnectionRepository _connections = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeCredentialProtector _protector = new();
    private readonly RecordingAuditWriter _audit = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakeClock _clock = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ConnectionService Service() => new(_connections, _uow, _protector, _audit, _currentUser, _clock);

    private static SaveConnectionRequest Request(
        string? name = "Vendas",
        string? host = "db.local",
        int? port = 5432,
        string? password = Password,
        DatabaseKind? kind = DatabaseKind.PostgreSql,
        string? description = null,
        string? database = "vendas",
        string? username = "leitor",
        bool? useEncryption = true) => new()
        {
            Name = name,
            Description = description,
            Kind = kind,
            Host = host,
            Port = port,
            Database = database,
            Username = username,
            Password = password,
            UseEncryption = useEncryption,
        };

    [Fact]
    public async Task Create_encrypts_the_password_and_audits()
    {
        var result = await Service().CreateAsync(Request(name: "  Vendas "), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Name.ShouldBe("Vendas");
        var stored = _connections.Connections.ShouldHaveSingleItem();
        _protector.TryUnprotect(stored.PasswordCiphertext, stored.Id, out var password).ShouldBeTrue();
        password.ShouldBe(Password);
        var audit = _audit.Events.ShouldHaveSingleItem();
        audit.Type.ShouldBe(SecurityEventType.ConnectionCreated);
        audit.Actor.ShouldBe(_currentUser.UserId);
        audit.Details!["connectionId"].ShouldBe(stored.Id.ToString());
        audit.Details["connectionName"].ShouldBe("Vendas");
        _uow.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Create_rejects_a_name_already_in_use_ignoring_case_and_spaces()
    {
        await Service().CreateAsync(Request(name: "Vendas"), Ct);

        var result = await Service().CreateAsync(Request(name: " VENDAS "), Ct);

        result.Error!.Code.ShouldBe("connection_name_taken");
        _connections.Connections.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Create_maps_a_concurrent_duplicate_to_name_taken()
    {
        _uow.ThrowOnSave = new DuplicateKeyException("duplicate", new InvalidOperationException());

        var result = await Service().CreateAsync(Request(), Ct);

        result.Error!.Code.ShouldBe("connection_name_taken");
    }

    [Theory]
    [InlineData("name")]
    [InlineData("description")]
    [InlineData("kind")]
    [InlineData("host")]
    [InlineData("port")]
    [InlineData("database")]
    [InlineData("username")]
    [InlineData("password")]
    [InlineData("useEncryption")]
    public async Task Create_validates_each_field_without_echoing_the_password(string field)
    {
        var request = field switch
        {
            "name" => Request(name: "a"),
            "description" => Request(description: new string('d', 501)),
            "kind" => Request(kind: null),
            "host" => Request(host: "/var/run"),
            "port" => Request(port: 70000),
            "database" => Request(database: " "),
            "username" => Request(username: new string('u', 129)),
            "password" => Request(password: new string('p', 1025)),
            _ => Request(useEncryption: null),
        };

        var result = await Service().CreateAsync(request, Ct);

        result.Error!.Code.ShouldBe("validation_failed");
        result.Error.FieldErrors!.Keys.ShouldBe([field]);
        var messages = string.Join(' ', result.Error.FieldErrors.SelectMany(e => e.Value));
        messages.ShouldNotContain(request.Password!);
        _connections.Connections.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Create_requires_the_password(string? password)
    {
        var result = await Service().CreateAsync(Request(password: password), Ct);

        result.Error!.FieldErrors!.Keys.ShouldBe(["password"]);
    }

    [Fact]
    public async Task Create_keeps_spaces_in_the_password()
    {
        await Service().CreateAsync(Request(password: "  "), Ct);

        var stored = _connections.Connections.ShouldHaveSingleItem();
        _protector.TryUnprotect(stored.PasswordCiphertext, stored.Id, out var password);
        password.ShouldBe("  ");
    }

    [Fact]
    public async Task List_returns_connections_ordered_by_name()
    {
        await Service().CreateAsync(Request(name: "zeta"), Ct);
        await Service().CreateAsync(Request(name: "Alfa"), Ct);

        var list = await Service().ListAsync(Ct);

        list.Select(c => c.Name).ShouldBe(["Alfa", "zeta"]);
    }
}
