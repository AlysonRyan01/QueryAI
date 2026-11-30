using QueryAI.Api.Extensions;
using QueryAI.Application.Querying.Dtos;
using QueryAI.Application.Querying.Requests;
using QueryAI.Application.Querying.Services;

namespace QueryAI.Api.Endpoints;

internal static class QueryEndpoints
{
    public static IEndpointRouteBuilder MapQueryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/connections/{id:guid}/queries")
            .WithTags("Consultas")
            .RequireAuthorization();

        group.MapPost("", ExecuteAsync)
            .WithName("ExecuteStatement")
            .Produces<ExecutionResultDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> ExecuteAsync(
        Guid id,
        ExecuteStatementRequest request,
        HttpContext httpContext,
        QueryService queries,
        CancellationToken cancellationToken) =>
        (await queries.ExecuteAsync(id, request, cancellationToken)).ToHttpResult(httpContext, TypedResults.Ok);
}
