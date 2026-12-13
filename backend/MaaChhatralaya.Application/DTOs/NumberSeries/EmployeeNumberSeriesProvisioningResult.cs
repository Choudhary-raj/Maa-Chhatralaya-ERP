namespace MaaChhatralaya.Application.DTOs.NumberSeries;

public enum EmployeeNumberSeriesProvisioningStatus
{
    Created,
    AlreadyExists,
    StudentSeriesMissing
}

public sealed record EmployeeNumberSeriesProvisioningResult(
    long TenantId,
    EmployeeNumberSeriesProvisioningStatus Status,
    string? Prefix,
    long? LastNumber);
