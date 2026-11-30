using QueryAI.Domain.Users.Policies;

namespace QueryAI.Domain.Tests.Users;

public sealed class PasswordPolicyTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void Requires_a_password_with_at_most_128_characters(int length, bool valid)
    {
        var result = PasswordPolicy.Validate(new string('x', length));

        result.IsSuccess.ShouldBe(valid);
        if (!valid)
        {
            result.Error!.Code.ShouldBe("validation_failed");
        }
    }

    [Fact]
    public void Null_is_invalid() => PasswordPolicy.Validate(null).IsFailure.ShouldBeTrue();
}
