using FluentValidation.TestHelper;
using GameLeaderboard.Infrastructure.DTOs.Leaderboard;
using GameLeaderboard.Infrastructure.Validators.Leaderboard;

namespace GameLeaderboard.UnitTests.Validators.Leaderboard;

public class SubmitScoreRequestValidatorTests
{
    private readonly SubmitScoreRequestValidator validator = new();

    [Fact]
    public void Should_pass_with_valid_request()
    {
        var request = new SubmitScoreRequest(10);

        var result = validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(-1)]
    public void Should_fail_with_invalid_amount(int amount)
    {
        var request = new SubmitScoreRequest(amount);

        var result = validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(r => r.Amount);
    }
}
