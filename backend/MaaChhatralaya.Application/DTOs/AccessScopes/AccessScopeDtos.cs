using System.ComponentModel.DataAnnotations;

namespace MaaChhatralaya.Application.DTOs.AccessScopes;

public sealed class AssignAccessScopeRequest : IValidatableObject
{
    [Required]
    [Range(1, long.MaxValue)]
    public long? UserId { get; set; }

    /// <summary>Must be the user's current primary role.</summary>
    [Required]
    [Range(1, long.MaxValue)]
    public long? RoleId { get; set; }

    /// <summary>Covers every Branch of the Hostel, including Branches added later.</summary>
    [Range(1, long.MaxValue)]
    public long? HostelId { get; set; }

    [Range(1, long.MaxValue)]
    public long? BranchId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if ((HostelId is null) == (BranchId is null))
        {
            yield return new ValidationResult(
                "Exactly one of HostelId and BranchId is required.",
                [nameof(HostelId), nameof(BranchId)]);
        }
    }
}

public sealed record AccessScopeResponse(
    long AccessScopeId,
    long UserId,
    long RoleId,
    long? HostelId,
    long? BranchId,
    long GrantedByUserId,
    DateTime GrantedAtUtc,
    long? RevokedByUserId,
    DateTime? RevokedAtUtc);

public sealed record UnscopedUser(long UserId, string Username, string FullName, long RoleId, string RoleCode);

public sealed record StaleAccessScope(AccessScopeResponse Scope, IReadOnlyList<string> Reasons);

/// <summary>
/// What must be mapped before scopes can ever be enforced. Read-only: nothing is created, and no
/// mapping is inferred from Staff or anywhere else. <see cref="ScopesEnforced"/> is always false.
/// </summary>
public sealed record AccessScopeReadiness(
    bool ScopesEnforced,
    IReadOnlyList<UnscopedUser> UsersWithoutScope,
    IReadOnlyList<StaleAccessScope> StaleScopes);
