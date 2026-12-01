using QueryAI.Domain.Questions.Enums;

namespace QueryAI.Domain.Questions.Errors;

public static class QuestionErrors
{
    public const string TimedOut =
        "A IA demorou demais para responder. Tente de novo ou escolha outro modelo.";

    public const string OffTopic = "Só respondo perguntas sobre os dados desta conexão.";

    public const string NothingDescribed =
        "A IA não encontrou na estrutura liberada tabelas que respondam a essa pergunta.";

    public static string MessageFor(QuestionFailureCode code) => code switch
    {
        QuestionFailureCode.NotConfigured =>
            "A IA não está configurada. O operador precisa definir QUERYAI_OPENROUTER_API_KEY.",
        QuestionFailureCode.NoModel => "Nenhum modelo definido. Adicione um modelo em Configurações.",
        QuestionFailureCode.ModelNotListed => "O modelo escolhido não está mais na lista. Escolha outro.",
        QuestionFailureCode.StructureNeverRead =>
            "A estrutura desta conexão ainda não foi lida. Abra a estrutura para lê-la.",
        QuestionFailureCode.StructureOutdated =>
            "A estrutura está desatualizada. Atualize a estrutura antes de perguntar.",
        QuestionFailureCode.NothingReleased =>
            "Não há tabela ou visão liberada nesta conexão. Libere itens na estrutura.",
        QuestionFailureCode.StructureTooLarge =>
            "A estrutura liberada é grande demais para uma pergunta. Bloqueie o que não for necessário.",
        QuestionFailureCode.PerMinute => "Limite de perguntas por minuto atingido.",
        QuestionFailureCode.PerDay => "Limite diário de perguntas atingido.",
        QuestionFailureCode.KeyRejected =>
            "O provedor recusou a chave. O operador precisa conferir QUERYAI_OPENROUTER_API_KEY.",
        QuestionFailureCode.NoCredits => "A conta no provedor não tem créditos suficientes.",
        QuestionFailureCode.ContentBlocked => "O provedor barrou o conteúdo desta pergunta.",
        QuestionFailureCode.ProviderRateLimited =>
            "O provedor limitou as chamadas. Aguarde antes de tentar de novo.",
        QuestionFailureCode.ModelUnavailable =>
            "O modelo está indisponível no provedor. Escolha outro modelo.",
        QuestionFailureCode.NoCompliantProvider =>
            "Nenhum provedor deste modelo atende às exigências, como a de não coletar dados. Escolha outro modelo ou peça ao operador para rever a configuração.",
        QuestionFailureCode.ProviderError => "O provedor de IA falhou. Tente de novo.",
        QuestionFailureCode.IncompleteAnswer =>
            "A resposta da IA veio incompleta. Simplifique a pergunta ou escolha outro modelo.",
        QuestionFailureCode.UnexpectedFormat =>
            "A IA respondeu fora do formato esperado. Tente de novo ou escolha outro modelo.",
        _ => "Não foi possível responder à pergunta.",
    };
}
