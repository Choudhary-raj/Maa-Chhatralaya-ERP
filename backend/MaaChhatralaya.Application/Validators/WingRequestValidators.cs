using FluentValidation;
using MaaChhatralaya.Application.DTOs.Wings;

namespace MaaChhatralaya.Application.Validators;

// Limits match the Wings columns (WingName 200, WingCode 50) and WingService. The
// code is trimmed by the service before storage, so its limit applies to the
// trimmed value; a blank code means "no code".
public sealed class CreateWingRequestValidator : AbstractValidator<CreateWingRequest>
{
    public CreateWingRequestValidator()
    {
        RuleFor(x => x.BranchId).GreaterThan(0);
        RuleFor(x => x.WingName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.WingCode)
            .Must(code => code is null || code.Trim().Length <= 50)
            .WithMessage("'Wing Code' must be 50 characters or fewer.");
    }
}

public sealed class UpdateWingRequestValidator : AbstractValidator<UpdateWingRequest>
{
    public UpdateWingRequestValidator()
    {
        RuleFor(x => x.WingName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.WingCode)
            .Must(code => code is null || code.Trim().Length <= 50)
            .WithMessage("'Wing Code' must be 50 characters or fewer.");
    }
}
