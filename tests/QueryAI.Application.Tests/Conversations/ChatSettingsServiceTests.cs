using QueryAI.Application.Conversations.Requests;
using QueryAI.Application.Conversations.Services;
using QueryAI.Application.Tests.Fakes;

namespace QueryAI.Application.Tests.Conversations;

public sealed class ChatSettingsServiceTests
{
    private readonly InMemoryChatSettingsRepository _repository = new();
    private readonly FakeUnitOfWork _uow = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ChatSettingsService Service() => new(_repository, _uow);

    [Fact]
    public async Task The_explanation_is_enabled_until_saved_otherwise()
    {
        (await Service().GetAsync(Ct)).ExplanationEnabled.ShouldBeTrue();
        _repository.Settings.ShouldBeNull();

        (await Service().SaveAsync(new SaveChatSettingsRequest(false), Ct)).IsSuccess.ShouldBeTrue();
        (await Service().GetAsync(Ct)).ExplanationEnabled.ShouldBeFalse();

        await Service().SaveAsync(new SaveChatSettingsRequest(true), Ct);
        (await Service().GetAsync(Ct)).ExplanationEnabled.ShouldBeTrue();
        _uow.SaveCount.ShouldBe(2);
    }

    [Fact]
    public async Task The_value_is_required()
    {
        var result = await Service().SaveAsync(new SaveChatSettingsRequest(null), Ct);

        result.Error!.Code.ShouldBe("validation_failed");
        _repository.Settings.ShouldBeNull();
    }
}
