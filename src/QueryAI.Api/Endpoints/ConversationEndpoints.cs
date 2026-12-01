using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http.HttpResults;
using QueryAI.Api.Extensions;
using QueryAI.Application.Conversations.Dtos;
using QueryAI.Application.Conversations.Models;
using QueryAI.Application.Conversations.Requests;
using QueryAI.Application.Conversations.Services;

namespace QueryAI.Api.Endpoints;

internal static class ConversationEndpoints
{
    private const string EventStream = "text/event-stream";

    public static IEndpointRouteBuilder MapConversationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/conversations")
            .WithTags("Chat")
            .RequireAuthorization();

        group.MapGet("", ListAsync)
            .WithName("ListConversations")
            .Produces<IReadOnlyList<ConversationSummaryDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/{id:guid}", GetAsync)
            .WithName("GetConversation")
            .Produces<ConversationDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", DeleteAsync)
            .WithName("DeleteConversation")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", StartAsync)
            .WithName("StartConversation")
            .Produces<string>(StatusCodes.Status200OK, EventStream)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/messages", ContinueAsync)
            .WithName("ContinueConversation")
            .Produces<string>(StatusCodes.Status200OK, EventStream)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> ListAsync(
        ConversationService conversations, CancellationToken cancellationToken) =>
        TypedResults.Ok(await conversations.ListAsync(cancellationToken));

    private static async Task<IResult> GetAsync(
        Guid id,
        HttpContext httpContext,
        ConversationService conversations,
        CancellationToken cancellationToken) =>
        (await conversations.GetAsync(id, cancellationToken)).ToHttpResult(httpContext, TypedResults.Ok);

    private static async Task<IResult> DeleteAsync(
        Guid id,
        HttpContext httpContext,
        ConversationService conversations,
        CancellationToken cancellationToken) =>
        (await conversations.DeleteAsync(id, cancellationToken)).ToHttpResult(httpContext, TypedResults.NoContent);

    private static async Task<IResult> StartAsync(
        StartConversationRequest request,
        HttpContext httpContext,
        ChatService chat,
        CancellationToken cancellationToken) =>
        (await chat.StartAsync(request, cancellationToken)).ToHttpResult(
            httpContext, reply => Events(httpContext, reply));

    private static async Task<IResult> ContinueAsync(
        Guid id,
        SendMessageRequest request,
        HttpContext httpContext,
        ChatService chat,
        CancellationToken cancellationToken) =>
        (await chat.ContinueAsync(id, request, cancellationToken)).ToHttpResult(
            httpContext, reply => Events(httpContext, reply));

    private static ServerSentEventsResult<object> Events(HttpContext httpContext, ChatReply reply)
    {
        httpContext.Response.Headers["X-Accel-Buffering"] = "no";
        return TypedResults.ServerSentEvents(ToItemsAsync(reply.Events));
    }

    private static async IAsyncEnumerable<SseItem<object>> ToItemsAsync(
        IAsyncEnumerable<ChatEvent> events,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var chatEvent in events.WithCancellation(cancellationToken))
        {
            yield return new SseItem<object>(chatEvent.Data, chatEvent.Name);
        }
    }
}
