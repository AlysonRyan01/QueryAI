using QueryAI.Domain.AiModels.Entities;

namespace QueryAI.Domain.Tests.AiModels;

public sealed class AiModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("openai/gpt-oss-20b")]
    [InlineData("nvidia/nemotron-3-ultra-550b-a55b:free")]
    public void A_provider_and_model_identifier_is_accepted(string modelId)
    {
        var model = AiModel.Create(modelId, "Modelo", structuredOutput: false, isDefault: true, Now);

        model.ModelId.ShouldBe(modelId);
        model.StructuredOutput.ShouldBeFalse();
        model.IsDefault.ShouldBeTrue();
        model.CreatedAtUtc.ShouldBe(Now);
    }

    [Theory]
    [InlineData("")]
    [InlineData("semprovedor")]
    [InlineData("/modelo")]
    [InlineData("provedor/")]
    [InlineData("provedor/com espaco")]
    public void Other_identifiers_are_rejected(string modelId) =>
        Should.Throw<ArgumentException>(() => AiModel.Create(modelId, "Modelo", true, false, Now));

    [Fact]
    public void Lengths_are_limited_to_200()
    {
        Should.Throw<ArgumentException>(
            () => AiModel.Create("p/" + new string('a', 199), "Modelo", true, false, Now));
        AiModel.Create("p/m", new string('n', 300), true, false, Now).Name.Length.ShouldBe(200);
        AiModel.Create("p/m", "  ", true, false, Now).Name.ShouldBe("p/m");
    }

    [Fact]
    public void The_default_mark_can_be_moved()
    {
        var model = AiModel.Create("p/m", "Modelo", true, false, Now);

        model.MarkDefault();
        model.IsDefault.ShouldBeTrue();
        model.ClearDefault();
        model.IsDefault.ShouldBeFalse();
    }
}
