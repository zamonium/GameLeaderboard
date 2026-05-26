using FluentValidation;
using GameLeaderboard.Infrastructure.DTOs.Admin;

namespace GameLeaderboard.Infrastructure.Validators.Admin;

public class ChangeUserRoleRequestValidator : AbstractValidator<ChangeUserRoleRequest>
{
    public ChangeUserRoleRequestValidator()
    {
        RuleFor(x => x.Role)
            .NotEmpty().WithMessage("Role is required.")
            .Must(r => r == "User" || r == "Admin").WithMessage("Role must be either 'User' or 'Admin'");
    }
}