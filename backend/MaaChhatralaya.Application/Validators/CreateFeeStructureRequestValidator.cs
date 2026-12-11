using FluentValidation;
using MaaChhatralaya.Application.DTOs.FeeStructures;

namespace MaaChhatralaya.Application.Validators;

public sealed class CreateFeeStructureRequestValidator
    : AbstractValidator<CreateFeeStructureRequest>
{
    public CreateFeeStructureRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.HostelFee)
            .GreaterThan(0);

        RuleFor(x => x.MessFee)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.SecurityFee)
            .GreaterThanOrEqualTo(0);
    }
}