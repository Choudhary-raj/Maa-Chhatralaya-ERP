using FluentValidation;
using MaaChhatralaya.Application.DTOs.Floors;

namespace MaaChhatralaya.Application.Validators;

// Limits match the Floors columns (FloorName 100) and FloorService. FloorNumber is
// any integer (zero and negative numbers are allowed for ground/basement floors).
public sealed class CreateFloorRequestValidator : AbstractValidator<CreateFloorRequest>
{
    public CreateFloorRequestValidator()
    {
        RuleFor(x => x.BranchId).GreaterThan(0);
        RuleFor(x => x.WingId).GreaterThan(0).When(x => x.WingId.HasValue);
        RuleFor(x => x.FloorNumber).NotNull();
        RuleFor(x => x.FloorName).NotEmpty().MaximumLength(100);
    }
}

public sealed class UpdateFloorRequestValidator : AbstractValidator<UpdateFloorRequest>
{
    public UpdateFloorRequestValidator()
    {
        RuleFor(x => x.FloorNumber).NotNull();
        RuleFor(x => x.FloorName).NotEmpty().MaximumLength(100);
    }
}
