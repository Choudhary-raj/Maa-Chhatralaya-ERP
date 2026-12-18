using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Students;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Domain.ReadModels;

namespace MaaChhatralaya.Application.Services;

public sealed class StudentListService(
    IStudentRepository studentRepository,
    ICurrentUserService currentUserService) : IStudentListService
{
    /// <summary>Upper bounds that keep a request cheap and the offset arithmetic far from overflowing.</summary>
    public const int MaxPageSize = 100;

    public const int MaxPage = 1_000_000;

    public const int MaxSearchLength = 100;

    public async Task<StudentListResponse> GetPageAsync(
        string? search,
        long? branchId,
        bool? isActive,
        int page,
        int pageSize)
    {
        // The controller validates the request; these checks keep the service safe for any other caller.
        if (page is < 1 or > MaxPage || pageSize is < 1 or > MaxPageSize ||
            branchId is <= 0 || search is { Length: > MaxSearchLength })
        {
            throw new BusinessRuleException("The student list request is not valid.");
        }

        var tenantId = currentUserService.TenantId;
        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        var result = await studentRepository.GetPageAsync(
            tenantId,
            new StudentListFilter(search, branchId, isActive, page, pageSize));

        return new StudentListResponse
        {
            Items = result.Items.Select(item => new StudentListItemDto
            {
                StudentId = item.StudentId,
                StudentCode = item.StudentCode,
                FullName = item.FullName,
                BranchId = item.BranchId,
                BranchName = item.BranchName,
                RoomId = item.RoomId,
                RoomNumber = item.RoomNumber,
                BedId = item.BedId,
                BedNumber = item.BedNumber,
                IsActive = item.IsActive
            }).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = result.TotalCount,
            TotalPages = (int)Math.Ceiling(result.TotalCount / (double)pageSize)
        };
    }
}
