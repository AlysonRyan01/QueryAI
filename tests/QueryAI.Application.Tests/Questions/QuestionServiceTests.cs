using QueryAI.Application.Questions.Dtos;
using QueryAI.Application.Questions.Requests;
using QueryAI.Application.Questions.Services;
using QueryAI.Application.Questions.Settings;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.AiModels.Entities;
using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Application.Tests.Questions;

public sealed class QuestionServiceTests : IDisposable
{
    private const string Question = "PERGUNTA-SIGILOSA sobre clientes";
    private readonly InMemoryDatabaseConnectionRepository _connections = new();
    private readonly InMemoryDatabaseStructureRepository _structures = new();
    private readonly InMemoryAiModelRepository _models = new();
    private readonly InMemoryQuestionRecordRepository _records = new();
    private readonly FakeAiChatClient _chat = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakeClock _clock = new();
    private readonly QuestionLimitSettings _limits = new();
    private readonly RecordingLogger<QuestionService> _logger = new();

    private readonly QuestionAdmission _admission = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _admission.Dispose();

    private QuestionService Service(TimeSpan? timeout = null) =>
        new(_connections, _structures, _models, _records, [new FakeSqlPromptRules()], _chat,
            new SqlGenerationService(_chat, _limits), _admission, _uow, _currentUser, _clock, _limits, new QuestionMetrics(),
            _logger)
        {
            Timeout = timeout ?? TimeSpan.FromSeconds(5),
        };

    private DatabaseConnection Saved(
        DatabaseKind kind = DatabaseKind.PostgreSql, bool read = true, bool released = true)
    {
        var access = new ConnectionAccess(kind, "db.local", 5432, "loja", "leitor", false);
        var connection = DatabaseConnection.Create("Loja", null, access, _clock.UtcNow);
        if (read)
        {
            connection.MarkStructureRead(_clock.UtcNow);
        }

        _connections.Add(connection);
        var clientes = DatabaseObject.Create(
            connection.Id,
            new ObservedObject("loja", "clientes", DatabaseObjectKind.Table, [new ObservedColumn("id", "integer", 1)]));
        if (!released)
        {
            clientes.SetExclusion(true);
        }

        _structures.AddRange([clientes]);
        return connection;
    }

    private AiModel Listed(string modelId = "provedor/padrao", bool isDefault = true)
    {
        var model = AiModel.Create(modelId, modelId, true, isDefault, _clock.UtcNow);
        _models.Add(model);
        return model;
    }

    private void Answering() => _chat.ReplyTables("loja.clientes").ReplyText("pronto").ReplySql("SELECT 1");

    private Task<Result<QuestionResultDto>> AskAsync(
        Guid connectionId, string? question = Question, Guid? modelId = null, TimeSpan? timeout = null) =>
        Service(timeout).AskAsync(connectionId, new AskQuestionRequest(question, modelId), Ct);

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task An_empty_question_is_invalid(string? question)
    {
        var result = await AskAsync(Saved().Id, question);

        result.Error!.Code.ShouldBe("validation_failed");
        _records.Records.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_question_above_2000_characters_is_invalid()
    {
        var result = await AskAsync(Saved().Id, new string('a', 2_001));

        result.Error!.Code.ShouldBe("validation_failed");
        _chat.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unknown_connections_and_other_databases_are_refused()
    {
        (await AskAsync(Guid.NewGuid())).Error!.Code.ShouldBe("connection_not_found");
        (await AskAsync(Saved(DatabaseKind.SqlServer).Id)).Error!.Code.ShouldBe("querying_not_supported");
        _records.Records.ShouldBeEmpty();
    }

    [Fact]
    public async Task Without_a_key_the_question_is_refused_and_recorded()
    {
        _chat.IsConfigured = false;
        Listed();

        await ShouldBeRefusedAsync(Saved().Id, "not_configured", model: null);
    }

    [Fact]
    public async Task Without_a_model_the_question_is_refused() =>
        await ShouldBeRefusedAsync(Saved().Id, "no_model", model: null);

    [Fact]
    public async Task A_model_outside_the_list_is_refused()
    {
        Listed();

        await ShouldBeRefusedAsync(Saved().Id, "model_not_listed", model: null, modelId: Guid.NewGuid());
    }

    [Fact]
    public async Task A_structure_never_read_is_refused()
    {
        Listed();

        await ShouldBeRefusedAsync(Saved(read: false).Id, "structure_never_read", "provedor/padrao");
    }

    [Fact]
    public async Task An_outdated_structure_is_refused()
    {
        Listed();
        var connection = Saved();
        connection.Update(
            "Loja", null, connection.Access with { Database = "outro" }, _clock.UtcNow);

        await ShouldBeRefusedAsync(connection.Id, "structure_outdated", "provedor/padrao");
    }

    [Fact]
    public async Task Nothing_released_is_refused()
    {
        Listed();

        await ShouldBeRefusedAsync(Saved(released: false).Id, "nothing_released", "provedor/padrao");
    }

    [Fact]
    public async Task A_list_that_does_not_fit_is_refused_before_the_call()
    {
        Listed();
        _limits.MaxContextCharacters = 10;

        await ShouldBeRefusedAsync(Saved().Id, "structure_too_large", "provedor/padrao");
    }

    [Fact]
    public async Task The_record_is_saved_as_running_before_the_call_and_completed_after()
    {
        Listed();
        var connection = Saved();
        Answering();
        var observed = new List<(QuestionStatus Status, int Saves)>();
        _chat.WhileCalling = () => observed.Add((_records.Records.Single().Status, _uow.SaveCount));

        var result = (await AskAsync(connection.Id)).Value;

        observed[0].ShouldBe((QuestionStatus.Running, 1));
        var record = _records.Records.ShouldHaveSingleItem();
        record.Status.ShouldBe(QuestionStatus.Answered);
        record.ModelId.ShouldBe("provedor/padrao");
        record.UserId.ShouldBe(_currentUser.UserId);
        record.ConnectionName.ShouldBe("Loja");
        record.InputTokens.ShouldBe(30);
        _uow.SaveCount.ShouldBe(2);
        result.RecordId.ShouldBe(record.Id);
        result.Status.ShouldBe(QuestionStatus.Answered);
        result.Sql.ShouldBe("SELECT 1");
        result.Model.ShouldBe("provedor/padrao");
        result.Code.ShouldBeNull();
        result.Message.ShouldBeNull();
        result.Cost.ShouldBe(0.003m);
    }

    [Fact]
    public async Task The_chosen_model_is_used_instead_of_the_default()
    {
        Listed();
        var other = Listed("provedor/outro", isDefault: false);
        Answering();

        var result = (await AskAsync(Saved().Id, modelId: other.Id)).Value;

        result.Model.ShouldBe("provedor/outro");
        _chat.Requests.ShouldAllBe(r => r.ModelId == "provedor/outro");
    }

    [Fact]
    public async Task Taking_too_long_times_out()
    {
        Listed();
        _chat.ReplyTables("loja.clientes").Hang();

        var result = (await AskAsync(Saved().Id, timeout: TimeSpan.FromMilliseconds(100))).Value;

        result.Status.ShouldBe(QuestionStatus.TimedOut);
        result.Message.ShouldNotBeNullOrWhiteSpace();
        _records.Records.Single().Status.ShouldBe(QuestionStatus.TimedOut);
        _records.Records.Single().InputTokens.ShouldBe(10);
        QuestionService.DefaultTimeout.ShouldBe(TimeSpan.FromSeconds(60));
    }

    [Fact]
    public async Task Cancellation_is_recorded_and_propagated()
    {
        Listed();
        _chat.Hang();
        var connection = Saved();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _chat.WhileCalling = cancellation.Cancel;

        await Should.ThrowAsync<OperationCanceledException>(
            () => Service().AskAsync(connection.Id, new AskQuestionRequest(Question, null), cancellation.Token));

        _records.Records.Single().Status.ShouldBe(QuestionStatus.Cancelled);
        _uow.SaveCount.ShouldBe(2);
    }

    [Fact]
    public async Task An_unexpected_failure_still_completes_the_record()
    {
        Listed();
        _chat.Fail(new InvalidOperationException("falha"));
        var connection = Saved();

        await Should.ThrowAsync<InvalidOperationException>(() => AskAsync(connection.Id));

        _records.Records.Single().Status.ShouldBe(QuestionStatus.ProviderFailed);
        _records.Records.Single().FailureCode.ShouldBe(QuestionFailureCode.ProviderError);
    }

    [Fact]
    public async Task A_chat_question_reports_the_record_and_the_off_topic_outcome()
    {
        Listed();
        _chat.ReplyTables("none").ReplyText("pronto");
        Guid? reported = null;

        var result = (await Service().AskAsync(
            Saved().Id,
            new AskQuestionRequest(Question, null),
            new QueryAI.Application.Questions.Models.QuestionContext(id => reported = id),
            Ct)).Value;

        result.OffTopic.ShouldBeTrue();
        reported.ShouldBe(result.RecordId);
    }

    [Fact]
    public async Task The_log_has_the_statement_and_never_the_question()
    {
        Listed();
        Answering();
        var connection = Saved();

        await AskAsync(connection.Id);

        var line = _logger.Messages.ShouldHaveSingleItem();
        line.ShouldContain(connection.Id.ToString());
        line.ShouldContain("provedor/padrao");
        line.ShouldContain("Answered");
        line.ShouldContain("SELECT 1");
        line.ShouldNotContain("PERGUNTA-SIGILOSA");
    }

    private async Task ShouldBeRefusedAsync(Guid connectionId, string code, string? model, Guid? modelId = null)
    {
        var result = (await AskAsync(connectionId, modelId: modelId)).Value;

        result.Status.ShouldBe(QuestionStatus.Refused);
        result.Code.ShouldBe(code);
        result.Message.ShouldNotBeNullOrWhiteSpace();
        result.Model.ShouldBe(model);
        _records.Records.ShouldHaveSingleItem().Status.ShouldBe(QuestionStatus.Refused);
        _chat.Requests.ShouldBeEmpty();
    }
}
