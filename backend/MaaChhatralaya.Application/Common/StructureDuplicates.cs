using MaaChhatralaya.Application.Common.Exceptions;

namespace MaaChhatralaya.Application.Common;

/// <summary>
/// Duplicate conditions for the optional Wing/Floor structure. Services pre-check
/// with the repository exists-methods (wing names normalized with
/// <see cref="WingNameNormalizer"/>); repositories translate the matching unique
/// index violations to the same <see cref="BusinessRuleException"/> message, so a
/// race that passes the pre-check fails with the identical condition.
/// </summary>
public static class StructureDuplicates
{
    public const string WingNameMessage =
        "A wing with this name already exists in the branch.";

    public const string WingCodeMessage =
        "A wing with this code already exists in the branch.";

    public const string FloorNumberInWingMessage =
        "A floor with this number already exists in the wing.";

    public const string FloorNumberWithoutWingMessage =
        "A floor with this number already exists in the branch without a wing.";

    public static BusinessRuleException WingName() => new(WingNameMessage);

    public static BusinessRuleException WingCode() => new(WingCodeMessage);

    public static BusinessRuleException FloorNumberInWing() =>
        new(FloorNumberInWingMessage);

    public static BusinessRuleException FloorNumberWithoutWing() =>
        new(FloorNumberWithoutWingMessage);

    public static BusinessRuleException FloorNumber(long? wingId) =>
        wingId.HasValue
            ? FloorNumberInWing()
            : FloorNumberWithoutWing();
}
