using FluentValidation;
using GameLeaderboard.Infrastructure.DTOs.Leaderboard;

namespace GameLeaderboard.Infrastructure.Validators.Leaderboard;

public class GetScoresRequestValidator : AbstractValidator<GetScoresRequest>
{
    private static readonly string[] AllowedSortFields =
        ["amount", "createdat", "username"];

    public GetScoresRequestValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("PageSize must be at least 1.")
            .LessThanOrEqualTo(100).WithMessage("PageSize must not exceed 100.");

        RuleFor(x => x.SortBy)
            .Must(sortBy => sortBy is null
                || AllowedSortFields.Contains(sortBy.ToLowerInvariant()))
            .WithMessage("SortBy must be one of: amount, createdAt, username.");
    }
}
