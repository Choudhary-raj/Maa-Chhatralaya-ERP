namespace MaaChhatralaya.Application.DTOs.Inventory;

public sealed class CreateInventoryItemRequest
{
    public string ItemName { get; set; }
        = string.Empty;

    public string Category { get; set; }
        = string.Empty;

    public string SerialNumber { get; set; }
        = string.Empty;

    public int Quantity { get; set; }

    public DateTime PurchaseDate { get; set; }
}