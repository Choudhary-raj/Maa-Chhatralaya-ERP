namespace MaaChhatralaya.Domain.Entities;

public class InventoryItem
{
    public long ItemId { get; set; }

    public long TenantId { get; set; }

    public string ItemName { get; set; }
        = string.Empty;

    public string Category { get; set; }
        = string.Empty;

    public string SerialNumber { get; set; }
        = string.Empty;

    public int Quantity { get; set; }

    public string Status { get; set; }
        = "Available";

    public DateTime PurchaseDate { get; set; }

    public DateTime CreatedAt { get; set; }
}