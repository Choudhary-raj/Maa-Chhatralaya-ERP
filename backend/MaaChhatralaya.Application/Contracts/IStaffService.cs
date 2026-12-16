using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Application.DTOs.Staff;

namespace MaaChhatralaya.Application.Contracts;

public interface IStaffService
{
    Task<CreateStaffResponse> CreateAsync(Staff staff);

    Task<List<CreateStaffResponse>> GetAllAsync(long? branchId = null, bool? isActive = null);

    Task<CreateStaffResponse> UpdateAsync(long staffId, UpdateStaffRequest request);

    Task DeactivateAsync(long staffId);
}
