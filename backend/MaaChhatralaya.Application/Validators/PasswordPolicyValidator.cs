using FluentValidation;

namespace MaaChhatralaya.Application.Validators;

public static class PasswordPolicyValidator
{
    public const string ErrorMessage =
        "Password must be 8 to 128 characters and contain uppercase, lowercase, numeric, and special characters.";

    public static bool IsValid(string? password)
    {
        return password is { Length: >= 8 and <= 128 }
            && password.Any(char.IsUpper)
            && password.Any(char.IsLower)
            && password.Any(char.IsDigit)
            && password.Any(character => !char.IsLetterOrDigit(character));
    }

    public static IRuleBuilderOptions<T, string> Apply<T>(
        this IRuleBuilderInitial<T, string> ruleBuilder)
    {
        return ruleBuilder
            .Must(IsValid)
            .WithMessage(ErrorMessage);
    }
}
