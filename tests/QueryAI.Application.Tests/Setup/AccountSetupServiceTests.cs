using QueryAI.Application.Abstractions.Persistence.Exceptions;
using QueryAI.Application.Setup.Enums;
using QueryAI.Application.Setup.Requests;
using QueryAI.Application.Setup.Services;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.Auditing.Enums;
using QueryAI.Domain.Users.Entities;

namespace QueryAI.Application.Tests.Setup;

public sealed class AccountSetupServiceTests
{
    private const string Password = "account-password-1";
    private readonly InMemoryUserRepository _users = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly RecordingAuditWriter _audit = new();
    private readonly FakeClock _clock = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AccountSetupService Service() => new(_users, _uow, _hasher, _audit, _clock);

    private static CreateAccountRequest ValidRequest() =>
        new(" Maria Silva ", "maria@example.com", Password, Password);

    [Fact]
    public async Task Status_reports_whether_the_account_exists()
    {
        (await Service().GetStatusAsync(Ct)).AccountExists.ShouldBeFalse();

        _users.Add(User.Create("Ana", "ana@example.com", "hash", _clock.UtcNow));

        (await Service().GetStatusAsync(Ct)).AccountExists.ShouldBeTrue();
    }

    [Fact]
    public async Task Creates_the_account_returns_a_session_and_audits()
    {
        var result = await Service().CreateAccountAsync(ValidRequest(), Ct);

        result.IsSuccess.ShouldBeTrue();
        var user = _users.Users.ShouldHaveSingleItem();
        user.Name.ShouldBe("Maria Silva");
        user.PasswordHash.ShouldBe(_hasher.Hash(Password));
        result.Value.User.Id.ShouldBe(user.Id);
        result.Value.SecurityStamp.ShouldBe(user.SecurityStamp);
        _audit.Events.ShouldContain(e => e.Type == SecurityEventType.AccountCreated && e.Target == user.Id);
    }

    [Fact]
    public async Task Rejects_a_second_account_and_audits_the_attempt()
    {
        _users.Add(User.Create("Ana", "ana@example.com", "hash", _clock.UtcNow));

        var result = await Service().CreateAccountAsync(ValidRequest(), Ct);

        result.Error!.Code.ShouldBe("account_already_exists");
        _users.Users.Count.ShouldBe(1);
        _audit.Events.ShouldContain(e => e.Type == SecurityEventType.AccountCreationRejected);
    }

    [Fact]
    public async Task Rejects_when_another_request_created_the_account_first()
    {
        _uow.ThrowOnSave = new DuplicateKeyException("duplicate", new InvalidOperationException());

        var result = await Service().CreateAccountAsync(ValidRequest(), Ct);

        result.Error!.Code.ShouldBe("account_already_exists");
        _users.Users.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Maria", "maria@example.com", "", "", "password")]
    [InlineData("Maria", "maria@example.com", Password, "different-password-1", "passwordConfirmation")]
    [InlineData("M", "maria@example.com", Password, Password, "name")]
    [InlineData("Maria", "not-an-email", Password, Password, "email")]
    public async Task Invalid_input_returns_field_errors(string name, string email, string password, string confirmation, string field)
    {
        var result = await Service().CreateAccountAsync(new CreateAccountRequest(name, email, password, confirmation), Ct);

        result.Error!.Code.ShouldBe("validation_failed");
        result.Error.FieldErrors!.ContainsKey(field).ShouldBeTrue();
        _users.Users.ShouldBeEmpty();
    }

    [Fact]
    public async Task Reset_removes_the_account_and_audits()
    {
        _users.Add(User.Create("Ana", "ana@example.com", "hash", _clock.UtcNow));

        (await Service().ResetAsync(Ct)).ShouldBe(AccountResetOutcome.Removed);

        _users.Users.ShouldBeEmpty();
        _audit.Events.ShouldContain(e => e.Type == SecurityEventType.AccountReset);
    }

    [Fact]
    public async Task Reset_without_account_does_nothing()
    {
        (await Service().ResetAsync(Ct)).ShouldBe(AccountResetOutcome.NoAccount);

        _audit.Events.ShouldBeEmpty();
        _uow.SaveCount.ShouldBe(0);
    }
}
