namespace MaaChhatralaya.API.Models;

public sealed class ErrorResponse
{
    public bool Success { get; set; }

    public string Message { get; set; }
        = string.Empty;

    public string? Details { get; set; }

    public string? ErrorCode { get; set; }

    public string? TraceId { get; set; }
}