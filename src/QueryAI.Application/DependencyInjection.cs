using Microsoft.Extensions.DependencyInjection;
using QueryAI.Application.AiModels.Services;
using QueryAI.Application.Auth.Services;
using QueryAI.Application.Connections.Services;
using QueryAI.Application.Conversations.Services;
using QueryAI.Application.Querying.Services;
using QueryAI.Application.Questions.Services;
using QueryAI.Application.Setup.Services;
using QueryAI.Application.Structures.Services;

namespace QueryAI.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<AccountSetupService>();
        services.AddScoped<ConnectionService>();
        services.AddScoped<ConnectionTestService>();
        services.AddScoped<StructureService>();
        services.AddScoped<QueryService>();
        services.AddSingleton<QueryMetrics>();
        services.AddScoped<QuestionService>();
        services.AddScoped<SqlGenerationService>();
        services.AddScoped<AiModelService>();
        services.AddSingleton<AiModelGate>();
        services.AddSingleton<QuestionMetrics>();
        services.AddSingleton<QuestionAdmission>();
        services.AddScoped<AiUsageService>();
        services.AddScoped<ChatService>();
        services.AddScoped<ChatSettingsService>();
        services.AddScoped<ConversationContext>();
        services.AddScoped<ConversationService>();
        services.AddScoped<ExplanationService>();
        return services;
    }
}
