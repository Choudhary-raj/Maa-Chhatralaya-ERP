namespace MaaChhatralaya.Application.Common.Exceptions;

public enum EmailDeliveryFailure
{
    Rejected,
    Connection,
    Timeout
}

public sealed class EmailDeliveryException(
    EmailDeliveryFailure failure,
    int? statusCode = null) : Exception("Email delivery failed.")
{
    public EmailDeliveryFailure Failure { get; } = failure;
    public int? StatusCode { get; } = statusCode;
}
