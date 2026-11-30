using QueryAI.Api.Extensions;
using QueryAI.Application.Connections.Dtos;
using QueryAI.Application.Connections.Requests;
using QueryAI.Application.Connections.Services;

namespace QueryAI.Api.Endpoints;

internal static class ConnectionEndpoints
{
    private const string BasePath = "/api/connections";

    public static IEndpointRouteBuilder MapConnectionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(BasePath).WithTags("Conexões").RequireAuthorization();

        group.MapGet("", ListAsync)
            .WithName("ListConnections")
            .Produces<IReadOnlyList<ConnectionDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("", CreateAsync)
            .WithName("CreateConnection")
            .Produces<ConnectionDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id:guid}", GetAsync)
            .WithName("GetConnection")
            .Produces<ConnectionDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id:guid}", UpdateAsync)
            .WithName("UpdateConnection")
            .Produces<ConnectionDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:guid}", DeleteAsync)
            .WithName("DeleteConnection")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/test", TestDraftAsync)
            .WithName("TestConnectionDraft")
            .Produces<ConnectionTestResultDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/{id:guid}/test", TestSavedAsync)
            .WithName("TestConnection")
            .Produces<ConnectionTestResultDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> ListAsync(ConnectionService connections, CancellationToken cancellationToken) =>
        TypedResults.Ok(await connections.ListAsync(cancellationToken));

    private static async Task<IResult> CreateAsync(
        SaveConnectionRequest request,
        HttpContext httpContext,
        ConnectionService connections,
        CancellationToken cancellationToken) =>
        (await connections.CreateAsync(request, cancellationToken))
            .ToHttpResult(httpContext, connection => TypedResults.Created($"{BasePath}/{connection.Id}", connection));

    private static async Task<IResult> GetAsync(
        Guid id,
        HttpContext httpContext,
        ConnectionService connections,
        CancellationToken cancellationToken) =>
        (await connections.GetAsync(id, cancellationToken)).ToHttpResult(httpContext, TypedResults.Ok);

    private static async Task<IResult> UpdateAsync(
        Guid id,
        SaveConnectionRequest request,
        HttpContext httpContext,
        ConnectionService connections,
        CancellationToken cancellationToken) =>
        (await connections.UpdateAsync(id, request, cancellationToken)).ToHttpResult(httpContext, TypedResults.Ok);

    private static async Task<IResult> DeleteAsync(
        Guid id,
        HttpContext httpContext,
        ConnectionService connections,
        CancellationToken cancellationToken) =>
        (await connections.DeleteAsync(id, cancellationToken))
            .ToHttpResult(httpContext, () => TypedResults.NoContent());

    private static async Task<IResult> TestDraftAsync(
        ConnectionAccessRequest request,
        HttpContext httpContext,
        ConnectionTestService tests,
        CancellationToken cancellationToken) =>
        (await tests.TestDraftAsync(request, cancellationToken)).ToHttpResult(httpContext, TypedResults.Ok);

    private static async Task<IResult> TestSavedAsync(
        Guid id,
        HttpContext httpContext,
        ConnectionTestService tests,
        CancellationToken cancellationToken) =>
        (await tests.TestSavedAsync(id, cancellationToken)).ToHttpResult(httpContext, TypedResults.Ok);
}
