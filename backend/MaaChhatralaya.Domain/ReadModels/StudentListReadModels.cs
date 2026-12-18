namespace MaaChhatralaya.Domain.ReadModels;

/// <summary>Filter and page request of the student list. The search is plain text; the repository escapes it.</summary>
public sealed record StudentListFilter(
    string? Search,
    long? BranchId,
    bool? IsActive,
    int Page,
    int PageSize);

/// <summary>
/// One student row of the list. It deliberately carries no contact data (mobile, email, address). The branch, room
/// and bed names are null when the referenced record no longer exists.
/// </summary>
public sealed record StudentListItem(
    long StudentId,
    string StudentCode,
    string FullName,
    long BranchId,
    string? BranchName,
    long RoomId,
    string? RoomNumber,
    long BedId,
    string? BedNumber,
    bool IsActive);

/// <summary>One page of students plus the number of students matching the filter across all pages.</summary>
public sealed record StudentListPage(IReadOnlyList<StudentListItem> Items, int TotalCount);
