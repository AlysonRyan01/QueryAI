using Microsoft.AspNetCore.Authorization;

namespace QueryAI.Api.Setup;

internal static class AuthorizationSetup
{
    public static IServiceCollection AddQueryAIAuthorization(this IServiceCollection services)
    {
        var authenticated = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        services.AddAuthorizationBuilder()
            .SetDefaultPolicy(authenticated)
            .SetFallbackPolicy(authenticated);
        return services;
    }
}
