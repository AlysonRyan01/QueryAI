using Microsoft.Extensions.Options;
using QueryAI.Api.Extensions;
using QueryAI.Api.Options;
using QueryAI.Api.Setup;
using QueryAI.Application.Auth.Dtos;
using QueryAI.Application.Setup.Dtos;
using QueryAI.Application.Setup.Requests;
using QueryAI.Application.Setup.Services;

namespace QueryAI.Api.Endpoints;

internal static class SetupEndpoints
{
    public static IEndpointRouteBuilder MapSetupEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/setup").WithTags("Primeiro acesso").AllowAnonymous();

        group.MapGet("/status", GetStatusAsync)
            .WithName("GetSetupStatus")
            .Produces<SetupStatusDto>();

        group.MapPost("/account", CreateAccountAsync)
            .RequireRateLimiting(RateLimitingSetup.LoginPolicy)
            .WithName("CreateAccount")
            .Produces<CurrentUserDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return app;
    }

    private static async Task<IResult> GetStatusAsync(AccountSetupService setup, CancellationToken cancellationToken) =>
        TypedResults.Ok(await setup.GetStatusAsync(cancellationToken));

    private static async Task<IResult> CreateAccountAsync(
        CreateAccountRequest request,
        HttpContext httpContext,
        AccountSetupService setup,
        IOptions<SecurityOptions> security,
        IHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        if (AuthenticationSetup.HttpsRequiredError(httpContext, security.Value, environment) is { } httpsRequired)
        {
            return httpsRequired.ToProblem(httpContext);
        }

        var result = await setup.CreateAccountAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.ToProblem(httpContext);
        }

        await httpContext.SignInSessionAsync(result.Value);
        return TypedResults.Created("/api/auth/me", result.Value.User);
    }
}
