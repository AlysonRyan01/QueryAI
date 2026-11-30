using QueryAI.Api.Extensions;
using QueryAI.Application.Questions.Dtos;
using QueryAI.Application.Questions.Requests;
using QueryAI.Application.Questions.Services;

namespace QueryAI.Api.Endpoints;

internal static class QuestionEndpoints
{
    public static IEndpointRouteBuilder MapQuestionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/connections/{id:guid}/questions")
            .WithTags("Perguntas")
            .RequireAuthorization();

        group.MapPost("", AskAsync)
            .WithName("AskQuestion")
            .Produces<QuestionResultDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> AskAsync(
        Guid id,
        AskQuestionRequest request,
        HttpContext httpContext,
        QuestionService questions,
        CancellationToken cancellationToken) =>
        (await questions.AskAsync(id, request, cancellationToken)).ToHttpResult(httpContext, TypedResults.Ok);
}
