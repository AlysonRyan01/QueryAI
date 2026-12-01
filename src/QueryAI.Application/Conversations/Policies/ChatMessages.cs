using QueryAI.Domain.Querying.Enums;

namespace QueryAI.Application.Conversations.Policies;

public static class ChatMessages
{
    public const string ExplanationDisabled = "Explicação desligada.";
    public const string NoRows = "Nenhum resultado encontrado.";
    public const string ExplanationFailed = "A explicação não pôde ser gerada.";
    public const string TooLargeToExplain =
        "A explicação não pôde ser gerada: as linhas do resultado são grandes demais.";
    public const string Cancelled = "Resposta cancelada.";
    public const string Unfinished = "Não foi possível concluir a resposta. Tente de novo.";

    public static string PartialExplanation(int rows) =>
        $"A explicação considerou apenas as primeiras {rows} linhas do resultado.";

    public static string ExecutionFailure(ExecutionStatus status) => status switch
    {
        ExecutionStatus.TimedOut => "A consulta passou de 30 segundos e foi interrompida.",
        ExecutionStatus.CredentialsRejected => "Usuário ou senha recusados pelo banco.",
        ExecutionStatus.Unreachable => "Não foi possível alcançar o servidor do banco.",
        ExecutionStatus.CredentialsUnreadable => "A senha salva não pode ser lida. Edite a conexão.",
        _ => "O banco não conseguiu executar a consulta.",
    };
}
