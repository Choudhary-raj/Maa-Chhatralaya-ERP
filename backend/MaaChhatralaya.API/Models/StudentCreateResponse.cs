namespace MaaChhatralaya.API.Models;

public sealed class StudentCreateResponse : ApiResponse<bool>
{
    public string StudentCode { get; set; } = string.Empty;
}
