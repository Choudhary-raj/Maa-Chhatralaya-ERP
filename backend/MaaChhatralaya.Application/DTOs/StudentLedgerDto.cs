namespace MaaChhatralaya.Application.DTOs;

public class StudentLedgerDto
{
    public long StudentId { get; set; }

    public decimal TotalFee { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal PendingAmount { get; set; }
}