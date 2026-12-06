namespace MaaChhatralaya.Domain.Entities;
public class BedAllocation
{
    public long Id { get; set; }

    public long StudentId { get; set; }

    public long BedId { get; set; }

    public DateTime AllocationDate { get; set; }

    public DateTime? CheckoutDate { get; set; }

    public bool IsActive { get; set; } = true;

    public Student? Student { get; set; }

    public Bed? Bed { get; set; }
}
