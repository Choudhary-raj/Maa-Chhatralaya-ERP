using FluentValidation;
using MaaChhatralaya.Application.DTOs.Subscriptions;

namespace MaaChhatralaya.Application.Validators;

public sealed class SubscriptionPlanRequestValidator
    : AbstractValidator<SubscriptionPlanRequest>
{
    public SubscriptionPlanRequestValidator()
    {
        RuleFor(request => request.Code)
            .NotEmpty()
            .MaximumLength(40)
            .Matches("^[A-Za-z0-9_-]+$");

        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => request.Description)
            .MaximumLength(500);

        RuleFor(request => request.Currency)
            .NotEmpty()
            .Length(3)
            .Matches("^[A-Za-z]{3}$");

        RuleFor(request => request.MonthlyPrice)
            .GreaterThanOrEqualTo(0)
            .When(request => request.MonthlyPrice.HasValue);

        RuleFor(request => request.AnnualPrice)
            .GreaterThanOrEqualTo(0)
            .When(request => request.AnnualPrice.HasValue);

        RuleFor(request => request.MaxActiveUsers)
            .GreaterThanOrEqualTo(0)
            .When(request => request.MaxActiveUsers.HasValue);

        RuleFor(request => request.MaxStudents)
            .GreaterThanOrEqualTo(0)
            .When(request => request.MaxStudents.HasValue);

        RuleFor(request => request.MaxBranches)
            .GreaterThanOrEqualTo(0)
            .When(request => request.MaxBranches.HasValue);

        RuleFor(request => request.MaxHostels)
            .GreaterThanOrEqualTo(0)
            .When(request => request.MaxHostels.HasValue);

        RuleFor(request => request.MaxActiveBeds)
            .GreaterThanOrEqualTo(0)
            .When(request => request.MaxActiveBeds.HasValue);

        RuleFor(request => request)
            .Must(request =>
                !request.IsCustomPricing ||
                (request.MonthlyPrice is null &&
                 request.AnnualPrice is null))
            .WithMessage(
                "Custom-priced plans must not specify fixed monthly or annual prices.");
    }
}

public sealed class AssignSubscriptionPlanRequestValidator
    : AbstractValidator<AssignSubscriptionPlanRequest>
{
    public AssignSubscriptionPlanRequestValidator()
    {
        RuleFor(request => request.PlanId).GreaterThan(0);
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class TrialDurationRequestValidator
    : AbstractValidator<TrialDurationRequest>
{
    public TrialDurationRequestValidator()
    {
        RuleFor(request => request.DurationDays)
            .InclusiveBetween(1, 3650);
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class SubscriptionActionRequestValidator
    : AbstractValidator<SubscriptionActionRequest>
{
    public SubscriptionActionRequestValidator()
    {
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(500);
    }
}
