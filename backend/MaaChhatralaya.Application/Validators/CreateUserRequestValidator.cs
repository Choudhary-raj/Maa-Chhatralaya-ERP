using FluentValidation;
using MaaChhatralaya.Application.DTOs.Users;

namespace MaaChhatralaya.Application.Validators;

public class CreateUserRequestValidator : AbstractValidator<CreateUserRequestDto>
{
    public CreateUserRequestValidator()
    {
        RuleFor(request => request.Password)
            .Apply();
    }
}
