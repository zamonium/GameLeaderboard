using FluentValidation;
using GameLeaderboard.Infrastructure.DTOs.Auth;

namespace GameLeaderboard.Infrastructure.Validators.Auth;

public class RefreshRequestValidator : AbstractValidator<RefreshRequest>
{
    public RefreshRequestValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("Refresh token is required.");
    }
}