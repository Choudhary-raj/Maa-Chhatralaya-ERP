using FluentValidation;
using MaaChhatralaya.Application.DTOs.Inventory;

namespace MaaChhatralaya.Application.Validators;

public sealed class CreateInventoryItemRequestValidator
    : AbstractValidator<CreateInventoryItemRequest>
{
    public CreateInventoryItemRequestValidator()
    {
        RuleFor(x => x.ItemName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Category)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.SerialNumber)
            .MaximumLength(100);

        RuleFor(x => x.PurchaseDate)
            .NotEmpty();
    }
}