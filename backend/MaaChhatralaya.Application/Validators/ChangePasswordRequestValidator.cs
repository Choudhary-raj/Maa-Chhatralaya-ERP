using FluentValidation;
using MaaChhatralaya.Application.DTOs.Auth;

namespace MaaChhatralaya.Application.Validators;

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(request => request.CurrentPassword)
            .NotEmpty();

        RuleFor(request => request.NewPassword)
            .Apply();
    }
}
