namespace MaaChhatralaya.Application.Common;

public static class PermissionCodes
{
    public const string TransferBalance = "finance.balance-transfer";
    public const string ReadFinancialReports = "finance.reporting.read";
    public const string ManageRoles = "rbac.roles.manage";

    public const string CorrectAttendance = "attendance.correct";
    public const string ViewAttendanceCorrections = "attendance.correction.view";

    /// <summary>
    /// Held by the built-in ADMIN and SUPER_ADMIN roles by definition, so a role created after
    /// the migration that seeded the grants has them too. Other roles need a grant.
    /// </summary>
    public static readonly IReadOnlyList<string> BuiltInOwnerPermissions =
        [CorrectAttendance, ViewAttendanceCorrections];

    public const string ViewStructure = "structure.view";
    public const string CreateWing = "structure.wing.create";
    public const string UpdateWing = "structure.wing.update";
    public const string DeactivateWing = "structure.wing.deactivate";
    public const string ReactivateWing = "structure.wing.reactivate";
    public const string CreateFloor = "structure.floor.create";
    public const string UpdateFloor = "structure.floor.update";
    public const string DeactivateFloor = "structure.floor.deactivate";
    public const string ReactivateFloor = "structure.floor.reactivate";
    public const string AssignRoomFloor = "structure.room.assign-floor";

    public static readonly IReadOnlyList<string> StructurePermissions =
    [
        ViewStructure,
        CreateWing,
        UpdateWing,
        DeactivateWing,
        ReactivateWing,
        CreateFloor,
        UpdateFloor,
        DeactivateFloor,
        ReactivateFloor,
        AssignRoomFloor
    ];
}
