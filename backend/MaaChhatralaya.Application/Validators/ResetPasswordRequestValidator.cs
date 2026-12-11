using FluentValidation;
using MaaChhatralaya.Application.DTOs.Auth;

namespace MaaChhatralaya.Application.Validators;

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(request => request.Token)
            .NotEmpty();

        RuleFor(request => request.NewPassword)
            .Apply();
    }
}
