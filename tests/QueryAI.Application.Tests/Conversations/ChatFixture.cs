using QueryAI.Application.Conversations.Models;
using QueryAI.Application.Conversations.Requests;
using QueryAI.Application.Conversations.Services;
using QueryAI.Application.Querying.Services;
using QueryAI.Application.Questions.Services;
using QueryAI.Application.Questions.Settings;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.AiModels.Entities;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Application.Tests.Conversations;

internal sealed class ChatFixture : IDisposable
{
    public const string Sql = "select id from loja.clientes";

    private readonly QuestionAdmission _admission = new();
    private readonly QuestionMetrics _questionMetrics = new();
    private readonly QueryMetrics _queryMetrics = new();
    private DatabaseConnection? _connection;

    public InMemoryDatabaseConnectionRepository Connections { get; } = new();

    public InMemoryDatabaseStructureRepository Structures { get; } = new();

    public InMemoryAiModelRepository Models { get; } = new();

    public InMemoryQuestionRecordRepository Questions { get; } = new();

    public InMemoryQueryRecordRepository Queries { get; } = new();

    public InMemoryConversationRepository Conversations { get; } = new();

    public InMemoryChatSettingsRepository Settings { get; } = new();

    public FakeAiChatClient Ai { get; } = new();

    public FakeSqlValidator Validator { get; } = new();

    public FakeSqlExecutor Executor { get; } = new();

    public FakeCredentialProtector Protector { get; } = new();

    public FakeUnitOfWork UnitOfWork { get; } = new();

    public FakeCurrentUser CurrentUser { get; } = new();

    public FakeClock Clock { get; } = new();

    public QuestionLimitSettings Limits { get; } = new();

    public RecordingLogger<ChatService> Logger { get; } = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ConversationContext Context() => new(Conversations, Structures, [Validator]);

    public ConversationService ConversationList() => new(Conversations, Connections, UnitOfWork);

    public ChatService Chat()
    {
        var questions = new QuestionService(
            Connections, Structures, Models, Questions, [new FakeSqlPromptRules()], Ai,
            new SqlGenerationService(Ai, Limits), _admission, UnitOfWork, CurrentUser, Clock, Limits,
            _questionMetrics, new RecordingLogger<QuestionService>());
        var queries = new QueryService(
            Connections, Structures, Queries, Questions, [Validator], [Executor], Protector, UnitOfWork,
            CurrentUser, Clock, _queryMetrics, new RecordingLogger<QueryService>());

        return new ChatService(
            Connections, Conversations, Settings, Models, Questions, [new FakeSqlPromptRules()], questions,
            queries, new ExplanationService(Ai, Limits), Context(), UnitOfWork, CurrentUser, Clock, Logger);
    }

    public DatabaseConnection Connection(DatabaseKind kind = DatabaseKind.PostgreSql)
    {
        if (kind == DatabaseKind.PostgreSql && _connection is not null)
        {
            return _connection;
        }

        var access = new ConnectionAccess(kind, "db.local", 5432, "loja", "leitor", false);
        var connection = DatabaseConnection.Create($"Loja {kind}", null, access, Clock.UtcNow);
        connection.SetPassword(Protector.Protect("Senha-Do-Banco", connection.Id));
        connection.MarkStructureRead(Clock.UtcNow);
        Connections.Add(connection);
        Structures.AddRange(
        [
            DatabaseObject.Create(connection.Id, new ObservedObject(
                "loja", "clientes", DatabaseObjectKind.Table, [new ObservedColumn("id", "integer", 1)])),
        ]);
        if (kind == DatabaseKind.PostgreSql)
        {
            _connection = connection;
        }

        return connection;
    }

    public void Model() => Models.Add(AiModel.Create("p/m", "Modelo", true, true, Clock.UtcNow));

    public void Answers(string sql = Sql) =>
        Ai.ReplyTables("loja.clientes").ReplyText("pronto").ReplySql(sql).ReplyExplanation("EXPLICACAO");

    public void Answering()
    {
        Model();
        Answers();
    }

    public async Task<List<ChatEvent>> StartAsync(string question, CancellationToken? cancellationToken = null)
    {
        var token = cancellationToken ?? Ct;
        var result = await Chat().StartAsync(new StartConversationRequest(Connection().Id, question), token);
        return await CollectAsync(result.Value, token);
    }

    public async Task<List<ChatEvent>> ContinueAsync(Guid conversationId, string question)
    {
        var result = await Chat().ContinueAsync(conversationId, new SendMessageRequest(question), Ct);
        return await CollectAsync(result.Value, Ct);
    }

    public void Dispose()
    {
        _admission.Dispose();
        _questionMetrics.Dispose();
        _queryMetrics.Dispose();
    }

    private static async Task<List<ChatEvent>> CollectAsync(ChatReply stream, CancellationToken cancellationToken)
    {
        var events = new List<ChatEvent>();
        await foreach (var chatEvent in stream.Events.WithCancellation(cancellationToken))
        {
            events.Add(chatEvent);
        }

        return events;
    }
}
