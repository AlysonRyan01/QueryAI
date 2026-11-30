using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Application.Abstractions.Ai.Interfaces;
using QueryAI.Application.Abstractions.Ai.Models;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class FakeAiModelCatalog : IAiModelCatalog
{
    public List<AiCatalogModel> Models { get; } = [];

    public bool Unavailable { get; set; }

    public int Calls { get; private set; }

    public void Add(string modelId, string? name = null, bool tools = true, bool structured = true) =>
        Models.Add(new AiCatalogModel(modelId, name ?? modelId, 1m, 2m, tools, structured));

    public Task<IReadOnlyList<AiCatalogModel>> ListAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return Unavailable
            ? Task.FromException<IReadOnlyList<AiCatalogModel>>(new AiCatalogUnavailableException())
            : Task.FromResult<IReadOnlyList<AiCatalogModel>>(Models);
    }
}
