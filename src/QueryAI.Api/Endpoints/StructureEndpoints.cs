using QueryAI.Api.Extensions;
using QueryAI.Application.Structures.Dtos;
using QueryAI.Application.Structures.Requests;
using QueryAI.Application.Structures.Services;

namespace QueryAI.Api.Endpoints;

internal static class StructureEndpoints
{
    public static IEndpointRouteBuilder MapStructureEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/connections/{id:guid}/structure")
            .WithTags("Estrutura")
            .RequireAuthorization();

        group.MapGet("", GetAsync)
            .WithName("GetStructure")
            .Produces<StructureDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/refresh", RefreshAsync)
            .WithName("RefreshStructure")
            .Produces<StructureRefreshResultDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/objects/{objectId:guid}", SetObjectExclusionAsync)
            .WithName("SetObjectExclusion")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/columns/{columnId:guid}", SetColumnExclusionAsync)
            .WithName("SetColumnExclusion")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> SetObjectExclusionAsync(
        Guid id,
        Guid objectId,
        ExclusionRequest request,
        HttpContext httpContext,
        StructureService structures,
        CancellationToken cancellationToken) =>
        (await structures.SetObjectExclusionAsync(id, objectId, request, cancellationToken))
            .ToHttpResult(httpContext, () => TypedResults.NoContent());

    private static async Task<IResult> SetColumnExclusionAsync(
        Guid id,
        Guid columnId,
        ExclusionRequest request,
        HttpContext httpContext,
        StructureService structures,
        CancellationToken cancellationToken) =>
        (await structures.SetColumnExclusionAsync(id, columnId, request, cancellationToken))
            .ToHttpResult(httpContext, () => TypedResults.NoContent());

    private static async Task<IResult> GetAsync(
        Guid id,
        HttpContext httpContext,
        StructureService structures,
        CancellationToken cancellationToken) =>
        (await structures.GetAsync(id, cancellationToken)).ToHttpResult(httpContext, TypedResults.Ok);

    private static async Task<IResult> RefreshAsync(
        Guid id,
        HttpContext httpContext,
        StructureService structures,
        CancellationToken cancellationToken) =>
        (await structures.RefreshAsync(id, cancellationToken)).ToHttpResult(httpContext, TypedResults.Ok);
}
