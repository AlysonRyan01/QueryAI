using QueryAI.Domain.Common.Errors;

namespace QueryAI.Domain.AiModels.Errors;

public static class AiModelErrors
{
    public static readonly Error NotConfigured = Error.Conflict(
        "ai_not_configured", "A IA não está configurada. O operador precisa definir QUERYAI_OPENROUTER_API_KEY.");

    public static readonly Error AlreadyListed =
        Error.Conflict("model_already_listed", "Este modelo já está na lista.");

    public static readonly Error LimitReached = Error.Conflict(
        "model_limit_reached", "A lista já tem o número máximo de modelos. Remova um antes de adicionar outro.");

    public static readonly Error NotFound =
        Error.Unprocessable("model_not_found", "O provedor não tem um modelo com esse identificador.");

    public static readonly Error NotCompatible = Error.Unprocessable(
        "model_not_compatible", "Este modelo não oferece uso de ferramentas, necessário para as perguntas.");

    public static readonly Error EntryNotFound =
        Error.NotFound("model_entry_not_found", "Modelo não encontrado na lista.");

    public static readonly Error CatalogUnavailable = Error.BadGateway(
        "ai_catalog_unavailable", "Não foi possível consultar os modelos do provedor. Tente de novo.");
}
