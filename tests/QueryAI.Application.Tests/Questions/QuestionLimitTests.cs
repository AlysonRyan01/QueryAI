using QueryAI.Application.Questions.Dtos;
using QueryAI.Application.Questions.Requests;
using QueryAI.Application.Questions.Services;
using QueryAI.Application.Questions.Settings;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.AiModels.Entities;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Application.Tests.Questions;

public sealed class QuestionLimitTests : IDisposable
{
    private readonly InMemoryDatabaseConnectionRepository _connections = new();
    private readonly InMemoryDatabaseStructureRepository _structures = new();
    private readonly InMemoryAiModelRepository _models = new();
    private readonly InMemoryQuestionRecordRepository _records = new();
    private readonly FakeAiChatClient _chat = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeClock _clock = new() { UtcNow = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero) };
    private readonly QuestionLimitSettings _limits = new() { QuestionsPerMinute = 2, QuestionsPerDay = 3 };
    private readonly QuestionAdmission _admission = new();
    private readonly QuestionMetrics _metrics = new();
    private DatabaseConnection? _connection;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _admission.Dispose();
        _metrics.Dispose();
    }

    private Guid ConnectionId()
    {
        if (_connection is null)
        {
            var access = new ConnectionAccess(DatabaseKind.PostgreSql, "db", 5432, "loja", "leitor", false);
            _connection = DatabaseConnection.Create("Loja", null, access, _clock.UtcNow);
            _connection.MarkStructureRead(_clock.UtcNow);
            _connections.Add(_connection);
            _structures.AddRange(
            [
                DatabaseObject.Create(_connection.Id, new ObservedObject(
                    "loja", "clientes", DatabaseObjectKind.Table, [new ObservedColumn("id", "integer", 1)])),
            ]);
            _models.Add(AiModel.Create("p/m", "Modelo", true, true, _clock.UtcNow));
        }

        return _connection.Id;
    }

    private async Task<QuestionResultDto> AskAsync()
    {
        var connectionId = ConnectionId();
        _chat.ReplyTables("loja.clientes").ReplyText("pronto").ReplySql("SELECT 1");
        var service = new QuestionService(
            _connections, _structures, _models, _records, [new FakeSqlPromptRules()], _chat,
            new SqlGenerationService(_chat, _limits), _admission, _uow, new FakeCurrentUser(), _clock, _limits,
            _metrics, new RecordingLogger<QuestionService>());
        var calls = _chat.Requests.Count;
        var result = (await service.AskAsync(connectionId, new AskQuestionRequest("pergunta"), Ct)).Value;
        if (_chat.Requests.Count == calls)
        {
            _chat.Clear();
        }

        return result;
    }

    private async Task<QuestionResultDto> AskAfterAsync(TimeSpan wait)
    {
        _clock.UtcNow = _clock.UtcNow.Add(wait);
        return await AskAsync();
    }

    [Fact]
    public async Task The_minute_limit_slides_over_60_seconds()
    {
        var start = _clock.UtcNow;
        (await AskAsync()).Status.ShouldBe(QuestionStatus.Answered);
        (await AskAfterAsync(TimeSpan.FromSeconds(30))).Status.ShouldBe(QuestionStatus.Answered);
        var calls = _chat.Requests.Count;

        var refused = await AskAfterAsync(TimeSpan.FromSeconds(29));

        refused.Status.ShouldBe(QuestionStatus.LimitReached);
        refused.Code.ShouldBe("per_minute");
        refused.Message.ShouldNotBeNullOrWhiteSpace();
        refused.RetryAtUtc.ShouldBe(start.AddSeconds(60));
        _chat.Requests.Count.ShouldBe(calls);
        _records.Records[^1].Status.ShouldBe(QuestionStatus.LimitReached);
        _records.Records[^1].CalledProvider.ShouldBeFalse();
        (await AskAfterAsync(TimeSpan.FromSeconds(2))).Status.ShouldBe(QuestionStatus.Answered);
    }

    [Fact]
    public async Task The_day_limit_follows_the_calendar_day_in_UTC()
    {
        _clock.UtcNow = new(2026, 11, 30, 23, 50, 0, TimeSpan.Zero);
        for (var index = 0; index < 3; index++)
        {
            (await AskAfterAsync(TimeSpan.FromMinutes(2))).Status.ShouldBe(QuestionStatus.Answered);
        }

        var refused = await AskAfterAsync(TimeSpan.FromMinutes(2));

        refused.Code.ShouldBe("per_day");
        refused.RetryAtUtc.ShouldBe(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
        (await AskAfterAsync(TimeSpan.FromMinutes(3))).Status.ShouldBe(QuestionStatus.Answered);
    }

    [Fact]
    public async Task Refusals_before_the_call_do_not_count()
    {
        ConnectionId();
        _chat.IsConfigured = false;
        for (var index = 0; index < 5; index++)
        {
            (await AskAsync()).Status.ShouldBe(QuestionStatus.Refused);
        }

        _chat.IsConfigured = true;

        (await AskAsync()).Status.ShouldBe(QuestionStatus.Answered);
        (await AskAsync()).Status.ShouldBe(QuestionStatus.Answered);
        (await AskAsync()).Status.ShouldBe(QuestionStatus.LimitReached);
        (await AskAsync()).Status.ShouldBe(QuestionStatus.LimitReached);
        (await AskAfterAsync(TimeSpan.FromMinutes(2))).Status.ShouldBe(QuestionStatus.Answered);
    }
}
