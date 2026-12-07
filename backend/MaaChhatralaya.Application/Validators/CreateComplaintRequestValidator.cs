using FluentValidation;
using MaaChhatralaya.Application.DTOs.Complaints;

namespace MaaChhatralaya.Application.Validators;

public sealed class CreateComplaintRequestValidator
    : AbstractValidator<CreateComplaintRequest>
{
    public CreateComplaintRequestValidator()
    {
        RuleFor(x => x.StudentId)
            .GreaterThan(0);

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .NotEmpty();

        RuleFor(x => x.Category)
            .NotEmpty()
            .MaximumLength(100);
    }
}