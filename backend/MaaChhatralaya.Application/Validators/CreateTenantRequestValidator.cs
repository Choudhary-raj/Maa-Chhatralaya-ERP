using FluentValidation;
using MaaChhatralaya.Application.DTOs.Subscriptions;

namespace MaaChhatralaya.Application.Validators;

public sealed class CreateTenantRequestValidator
    : AbstractValidator<CreateTenantRequest>
{
    public CreateTenantRequestValidator()
    {
        RuleFor(request => request.TenantCode)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(request => request.OrganizationName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.BusinessMode)
            .NotEmpty()
            .MaximumLength(50);
    }
}
