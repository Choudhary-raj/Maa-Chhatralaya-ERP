using FluentValidation;
using MaaChhatralaya.Application.DTOs.Students;

namespace MaaChhatralaya.Application.Validators;

public sealed class CreateStudentRequestValidator
    : AbstractValidator<CreateStudentRequest>
{
    public CreateStudentRequestValidator()
    {
        RuleFor(x => x.BranchId)
            .GreaterThan(0);

        RuleFor(x => x.RoomId)
            .GreaterThan(0);

        RuleFor(x => x.BedId)
            .GreaterThan(0);

        RuleFor(x => x.FullName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.MobileNumber)
            .NotEmpty()
            .MaximumLength(15);

        RuleFor(x => x.Email)
            .EmailAddress()
            .When(x =>
                !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Address)
            .NotEmpty()
            .MaximumLength(500);
    }
}