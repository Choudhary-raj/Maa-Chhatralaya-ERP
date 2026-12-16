using System.ComponentModel.DataAnnotations;

namespace MaaChhatralaya.Application.DTOs.BalanceTransfer;

public sealed class BalanceTransferRequest
{
    [Range(typeof(long), "1", "9223372036854775807")]
    public long SourceBranchId { get; set; }

    [Range(typeof(long), "1", "9223372036854775807")]
    public long DestinationBranchId { get; set; }

    [Required, StringLength(128)]
    public string IdempotencyKey { get; set; } = string.Empty;

    [Required, RegularExpression("^[0-9a-f]{64}$")]
    public string SnapshotToken { get; set; } = string.Empty;
}
