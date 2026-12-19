namespace MaaChhatralaya.Application.Common;

public static class PermissionCodes
{
    public const string TransferBalance = "finance.balance-transfer";
    public const string ReadFinancialReports = "finance.reporting.read";
    public const string ManageRoles = "rbac.roles.manage";

    /// <summary>
    /// Bulk attendance marking. Granted by migration to the built-in ADMIN, SUPER_ADMIN and WARDEN roles, the
    /// roles that mark attendance today. It is not delegable (see <see cref="BuiltInRoleOnlyPermissions"/>).
    /// </summary>
    public const string MarkAttendance = "attendance.mark";

    /// <summary>
    /// Reading attendance records, analytics and pending lists. Granted by migration to the built-in ADMIN,
    /// SUPER_ADMIN and WARDEN roles, the roles that read attendance today. It is not delegable (see
    /// <see cref="BuiltInRoleOnlyPermissions"/>).
    /// </summary>
    public const string ViewAttendance = "attendance.view";

    /// <summary>
    /// Reading the paged student list. Tenant-wide: it is NOT limited to a Hostel or Branch, because scoped access
    /// is not enforced yet (the branchId parameter of the list is a filter, not an access restriction). Granted by
    /// migration to the built-in customer roles that read students today (ADMIN, WARDEN, ACCOUNTANT), never SUPER_ADMIN, and not
    /// delegable to custom roles (see <see cref="IsBuiltInRoleOnly"/>).
    /// </summary>
    public const string ViewStudents = "student.view";

    /// <summary>
    /// Customer-data read permissions the platform-only SUPER_ADMIN must never hold. Only these are skipped when a
    /// SUPER_ADMIN assigns a shared built-in customer role; add every new customer-data permission here.
    /// </summary>
    public static readonly IReadOnlyList<string> PlatformExcludedCustomerDataPermissions = [ViewStudents];

    /// <summary>
    /// The shared roles that hold <see cref="ViewStudents"/>: the three customer roles of the legacy read gate (SUPER_ADMIN is platform-only and excluded).
    /// Kept apart from <see cref="BuiltInRoleOnlyRoleCodes"/>, which ACCOUNTANT must not join (it reads no attendance).
    /// </summary>
    public static readonly IReadOnlyList<string> StudentViewBuiltInRoleCodes =
        ["ADMIN", "WARDEN", "ACCOUNTANT"];

    /// <summary>True when only shared built-in roles can hold the permission (no delegation, cloning or stray grants).</summary>
    public static bool IsBuiltInRoleOnly(string code) =>
        BuiltInRoleOnlyPermissions.Contains(code) || string.Equals(code, ViewStudents, StringComparison.Ordinal);

    /// <summary>The shared built-in role codes allowed to hold a built-in-role-only permission.</summary>
    public static IReadOnlyList<string> BuiltInRoleCodesFor(string code) =>
        string.Equals(code, ViewStudents, StringComparison.Ordinal) ? StudentViewBuiltInRoleCodes : BuiltInRoleOnlyRoleCodes;

    public const string CorrectAttendance = "attendance.correct";
    public const string ViewAttendanceCorrections = "attendance.correction.view";

    /// <summary>
    /// Held by the built-in ADMIN and SUPER_ADMIN roles by definition, so a role created after
    /// the migration that seeded the grants has them too. Other roles need a grant.
    /// </summary>
    public static readonly IReadOnlyList<string> BuiltInOwnerPermissions =
        [CorrectAttendance, ViewAttendanceCorrections, ViewStaff];

    public const string ViewStaff = "staff.view";

    /// <summary>
    /// Permissions that only the shared built-in roles (<see cref="BuiltInRoleOnlyRoleCodes"/>) can hold, because
    /// nothing yet limits a delegated holder to the Hostel or Branch it was meant for. A stored grant row on any
    /// other role never confers them, granting or cloning them is refused, and revoking a stray row stays possible.
    /// </summary>
    public static readonly IReadOnlyList<string> BuiltInRoleOnlyPermissions = [MarkAttendance, ViewAttendance];

    /// <summary>The shared system roles that hold <see cref="BuiltInRoleOnlyPermissions"/> through their stored grants.</summary>
    public static readonly IReadOnlyList<string> BuiltInRoleOnlyRoleCodes = ["ADMIN", "SUPER_ADMIN", "WARDEN"];

    /// <summary>
    /// Permissions only the built-in ADMIN and SUPER_ADMIN roles can hold, because nothing yet limits
    /// a delegated holder to the Hostel or Branch it was meant for. A stored grant row never confers
    /// them, and the role-administration API refuses to create one.
    /// </summary>
    public static readonly IReadOnlyList<string> OwnerOnlyPermissions = [ViewStaff];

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
