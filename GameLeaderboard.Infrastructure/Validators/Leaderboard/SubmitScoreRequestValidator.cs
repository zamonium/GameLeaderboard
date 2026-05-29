using FluentValidation;
using GameLeaderboard.Infrastructure.DTOs.Leaderboard;

namespace GameLeaderboard.Infrastructure.Validators.Leaderboard;

public class SubmitScoreRequestValidator : AbstractValidator<SubmitScoreRequest>
{
    public SubmitScoreRequestValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThanOrEqualTo(0).WithMessage("Amount must be equal or greater than 0.");
    }
}
