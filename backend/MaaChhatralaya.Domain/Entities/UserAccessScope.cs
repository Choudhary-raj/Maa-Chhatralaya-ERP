namespace MaaChhatralaya.Domain.Entities;

/// <summary>
/// Grants a user, for one of their roles, access to one Hostel or one Branch. A Hostel scope covers
/// every Branch of that Hostel, including Branches added later. Nothing enforces scopes yet.
/// Rows are never deleted: a scope is ended by recording its revocation.
/// </summary>
public class UserAccessScope
{
    public long UserAccessScopeId { get; set; }

    public long TenantId { get; set; }

    public long UserId { get; set; }

    public long RoleId { get; set; }

    /// <summary>Exactly one of <see cref="HostelId"/> and <see cref="BranchId"/> is set.</summary>
    public long? HostelId { get; set; }

    public long? BranchId { get; set; }

    public long GrantedByUserId { get; set; }

    public DateTime GrantedAtUtc { get; set; }

    public long? RevokedByUserId { get; set; }

    public DateTime? RevokedAtUtc { get; set; }
}
