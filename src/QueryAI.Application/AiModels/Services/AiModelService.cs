using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Application.Abstractions.Ai.Interfaces;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.AiModels.Dtos;
using QueryAI.Application.AiModels.Requests;
using QueryAI.Application.AiModels.Validations;
using QueryAI.Application.Common.Extensions;
using QueryAI.Application.Questions.Settings;
using QueryAI.Domain.AiModels.Entities;
using QueryAI.Domain.AiModels.Errors;
using QueryAI.Domain.Common.Interfaces;
using QueryAI.Domain.Common.Results;

namespace QueryAI.Application.AiModels.Services;

public sealed class AiModelService(
    IAiModelRepository models,
    IAiChatClient chat,
    IAiModelCatalog catalog,
    IUnitOfWork unitOfWork,
    IClock clock,
    QuestionLimitSettings limits,
    AiModelGate gate)
{
    private const int MaxSearchResults = 50;
    private static readonly AddAiModelRequestValidator AddValidator = new();
    private static readonly CatalogSearchValidator SearchValidator = new();

    public async Task<AiSettingsDto> GetSettingsAsync(CancellationToken cancellationToken)
    {
        var listed = await models.ListAsync(cancellationToken);
        return new AiSettingsDto(
            chat.IsConfigured,
            chat.AllowsDataCollection,
            listed.Select(AiModelDto.From).ToList(),
            new AiLimitsDto(limits.QuestionsPerMinute, limits.QuestionsPerDay));
    }

    public async Task<Result<IReadOnlyList<CatalogModelDto>>> SearchCatalogAsync(
        string? search, CancellationToken cancellationToken)
    {
        if (await SearchValidator.ValidateToErrorAsync(new CatalogSearchRequest(search), cancellationToken)
            is { } invalid)
        {
            return invalid;
        }

        if (!chat.IsConfigured)
        {
            return AiModelErrors.NotConfigured;
        }

        var available = await ReadCatalogAsync(cancellationToken);
        if (available is null)
        {
            return AiModelErrors.CatalogUnavailable;
        }

        var text = search?.Trim() ?? string.Empty;
        return available
            .Where(m => m.SupportsTools
                && (m.ModelId.Contains(text, StringComparison.OrdinalIgnoreCase)
                    || m.Name.Contains(text, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .Take(MaxSearchResults)
            .Select(CatalogModelDto.From)
            .ToList();
    }

    public async Task<Result<AiModelDto>> AddAsync(AddAiModelRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await AddValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        if (!chat.IsConfigured)
        {
            return AiModelErrors.NotConfigured;
        }

        var available = await ReadCatalogAsync(cancellationToken);
        if (available is null)
        {
            return AiModelErrors.CatalogUnavailable;
        }

        var modelId = request.ModelId!.Trim();
        var found = available.FirstOrDefault(m => m.ModelId == modelId);
        if (found is null)
        {
            return AiModelErrors.NotFound;
        }

        if (!found.SupportsTools)
        {
            return AiModelErrors.NotCompatible;
        }

        return await gate.RunAsync(() => SaveAsync(found, cancellationToken), cancellationToken);
    }

    public Task<Result> RemoveAsync(Guid id, CancellationToken cancellationToken) =>
        gate.RunAsync(
            () => unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var listed = await models.ListAsync(token);
                    var model = listed.FirstOrDefault(m => m.Id == id);
                    if (model is null)
                    {
                        return Result.Failure(AiModelErrors.EntryNotFound);
                    }

                    models.Remove(model);
                    await unitOfWork.SaveChangesAsync(token);
                    if (model.IsDefault)
                    {
                        listed.FirstOrDefault(m => m.Id != id)?.MarkDefault();
                    }

                    return Result.Success();
                },
                cancellationToken),
            cancellationToken);

    public Task<Result> SetDefaultAsync(Guid id, CancellationToken cancellationToken) =>
        gate.RunAsync(
            () => unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var listed = await models.ListAsync(token);
                    var model = listed.FirstOrDefault(m => m.Id == id);
                    if (model is null)
                    {
                        return Result.Failure(AiModelErrors.EntryNotFound);
                    }

                    if (!model.IsDefault)
                    {
                        listed.FirstOrDefault(m => m.IsDefault)?.ClearDefault();
                        await unitOfWork.SaveChangesAsync(token);
                        model.MarkDefault();
                    }

                    return Result.Success();
                },
                cancellationToken),
            cancellationToken);

    private async Task<Result<AiModelDto>> SaveAsync(AiCatalogModel found, CancellationToken cancellationToken)
    {
        var listed = await models.ListAsync(cancellationToken);
        if (listed.Any(m => m.ModelId == found.ModelId))
        {
            return AiModelErrors.AlreadyListed;
        }

        if (listed.Count >= AiModel.MaxListed)
        {
            return AiModelErrors.LimitReached;
        }

        var model = AiModel.Create(
            found.ModelId, found.Name, found.SupportsStructuredOutput, listed.Count == 0, clock.UtcNow);
        models.Add(model);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AiModelDto.From(model);
    }

    private async Task<IReadOnlyList<AiCatalogModel>?> ReadCatalogAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await catalog.ListAsync(cancellationToken);
        }
        catch (AiCatalogUnavailableException)
        {
            return null;
        }
    }
}
