using QueryAI.Api.Extensions;
using QueryAI.Application.Conversations.Dtos;
using QueryAI.Application.Conversations.Requests;
using QueryAI.Application.Conversations.Services;

namespace QueryAI.Api.Endpoints;

internal static class ChatSettingsEndpoints
{
    public static IEndpointRouteBuilder MapChatSettingsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/chat/settings")
            .WithTags("Chat")
            .RequireAuthorization();

        group.MapGet("", GetAsync)
            .WithName("GetChatSettings")
            .Produces<ChatSettingsDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPut("", SaveAsync)
            .WithName("SaveChatSettings")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static async Task<IResult> GetAsync(ChatSettingsService settings, CancellationToken cancellationToken) =>
        TypedResults.Ok(await settings.GetAsync(cancellationToken));

    private static async Task<IResult> SaveAsync(
        SaveChatSettingsRequest request,
        HttpContext httpContext,
        ChatSettingsService settings,
        CancellationToken cancellationToken) =>
        (await settings.SaveAsync(request, cancellationToken)).ToHttpResult(httpContext, TypedResults.NoContent);
}
