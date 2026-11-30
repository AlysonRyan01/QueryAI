using Microsoft.Extensions.DependencyInjection;
using QueryAI.Application.Auth.Services;
using QueryAI.Application.Connections.Services;
using QueryAI.Application.Querying.Services;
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
        return services;
    }
}
