namespace MaaChhatralaya.Domain.Entities;

public class RecoveryCase
{
    public long Id { get; set; }

    public long TenantId { get; set; }

    public long StudentId { get; set; }

    public decimal PendingAmount { get; set; }

    public string Status { get; set; }
        = "Pending";

    public string Notes { get; set; }
        = string.Empty;

    public DateTime? PromiseToPayDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public long CreatedByUserId { get; set; }

    public DateTime? ReminderSentAt { get; set; }

}