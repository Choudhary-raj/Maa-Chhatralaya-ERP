using System.ComponentModel.DataAnnotations;

namespace MaaChhatralaya.Application.DTOs;

public class CreateFeePaymentDto
{
    [Required]
    public long TenantId { get; set; }

    [Required]
    public long StudentId { get; set; }

    [Range(1, 1000000)]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(50)]
    public string PaymentMode { get; set; }
        = string.Empty;

    [MaxLength(250)]
    public string Remarks { get; set; }
        = string.Empty;
}