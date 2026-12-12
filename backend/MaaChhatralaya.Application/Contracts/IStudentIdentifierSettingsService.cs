using MaaChhatralaya.Application.DTOs.Students;

namespace MaaChhatralaya.Application.Contracts;

public interface IStudentIdentifierSettingsService
{
    Task<StudentIdentifierSettingsResponse> GetAsync();

    Task<StudentIdentifierSettingsResponse> UpdateAsync(
        UpdateStudentIdentifierSettingsRequest request);
}
