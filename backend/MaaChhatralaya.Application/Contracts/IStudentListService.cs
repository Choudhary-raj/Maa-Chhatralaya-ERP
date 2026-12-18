using MaaChhatralaya.Application.DTOs.Students;

namespace MaaChhatralaya.Application.Contracts;

/// <summary>The paged, searchable student list of the authenticated tenant.</summary>
public interface IStudentListService
{
    /// <param name="search">Part of the full name or student code; null or blank means no text filter.</param>
    /// <param name="branchId">Optional filter. It narrows the list; it is not an access restriction.</param>
    /// <param name="isActive">Optional filter; null lists active and inactive students.</param>
    Task<StudentListResponse> GetPageAsync(
        string? search,
        long? branchId,
        bool? isActive,
        int page,
        int pageSize);
}
