using QueryAI.Api.Extensions;
using QueryAI.Application.AiModels.Dtos;
using QueryAI.Application.AiModels.Requests;
using QueryAI.Application.AiModels.Services;

namespace QueryAI.Api.Endpoints;

internal static class AiEndpoints
{
    public static IEndpointRouteBuilder MapAiEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ai")
            .WithTags("IA")
            .RequireAuthorization();

        group.MapGet("", GetSettingsAsync)
            .WithName("GetAiSettings")
            .Produces<AiSettingsDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/catalog", SearchCatalogAsync)
            .WithName("SearchAiCatalog")
            .Produces<IReadOnlyList<CatalogModelDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status502BadGateway);

        group.MapPost("/models", AddModelAsync)
            .WithName("AddAiModel")
            .Produces<AiModelDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status502BadGateway);

        group.MapDelete("/models/{id:guid}", RemoveModelAsync)
            .WithName("RemoveAiModel")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/models/{id:guid}/default", SetDefaultModelAsync)
            .WithName("SetDefaultAiModel")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/usage", GetUsageAsync)
            .WithName("GetAiUsage")
            .Produces<AiUsageDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static async Task<IResult> GetUsageAsync(AiUsageService usage, CancellationToken cancellationToken) =>
        TypedResults.Ok(await usage.GetAsync(cancellationToken));

    private static async Task<IResult> SearchCatalogAsync(
        string? search, HttpContext httpContext, AiModelService models, CancellationToken cancellationToken) =>
        (await models.SearchCatalogAsync(search, cancellationToken)).ToHttpResult(httpContext, TypedResults.Ok);

    private static async Task<IResult> AddModelAsync(
        AddAiModelRequest request,
        HttpContext httpContext,
        AiModelService models,
        CancellationToken cancellationToken) =>
        (await models.AddAsync(request, cancellationToken)).ToHttpResult(
            httpContext, model => TypedResults.Created($"/api/ai/models/{model.Id}", model));

    private static async Task<IResult> RemoveModelAsync(
        Guid id, HttpContext httpContext, AiModelService models, CancellationToken cancellationToken) =>
        (await models.RemoveAsync(id, cancellationToken)).ToHttpResult(httpContext, TypedResults.NoContent);

    private static async Task<IResult> SetDefaultModelAsync(
        Guid id, HttpContext httpContext, AiModelService models, CancellationToken cancellationToken) =>
        (await models.SetDefaultAsync(id, cancellationToken)).ToHttpResult(httpContext, TypedResults.NoContent);

    private static async Task<IResult> GetSettingsAsync(AiModelService models, CancellationToken cancellationToken) =>
        TypedResults.Ok(await models.GetSettingsAsync(cancellationToken));
}
