namespace MaaChhatralaya.Application.DTOs.Students;

public sealed class UpdateStudentRequest
{
    public string FullName { get; set; }
        = string.Empty;

    public string MobileNumber { get; set; }
        = string.Empty;

    public string Email { get; set; }
        = string.Empty;

    public string Address { get; set; }
        = string.Empty;
}
