namespace MaaChhatralaya.Application.DTOs.Students;

/// <summary>
/// One row of the student list. It carries no contact data: mobile number, email and address are never part of
/// the list (they stay on the existing role-gated student detail endpoints).
/// </summary>
public sealed class StudentListItemDto
{
    public long StudentId { get; set; }

    public string StudentCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public long BranchId { get; set; }

    public string? BranchName { get; set; }

    public long RoomId { get; set; }

    public string? RoomNumber { get; set; }

    public long BedId { get; set; }

    public string? BedNumber { get; set; }

    public bool IsActive { get; set; }
}

/// <summary>A page of the tenant's students. TotalCount and TotalPages describe the whole filtered result.</summary>
public sealed class StudentListResponse
{
    public List<StudentListItemDto> Items { get; set; } = [];

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }
}
