namespace MaaChhatralaya.Application.DTOs.Students;

public sealed class UpdateStudentIdentifierSettingsRequest
{
    public string Prefix { get; set; } = string.Empty;

    public string ConfigurationVersion { get; set; } = string.Empty;
}
