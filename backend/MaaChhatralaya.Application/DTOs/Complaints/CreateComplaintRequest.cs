namespace MaaChhatralaya.Application.DTOs.Complaints;

public sealed class CreateComplaintRequest
{
    public long StudentId { get; set; }

    public string Title { get; set; }
        = string.Empty;

    public string Description { get; set; }
        = string.Empty;

    public string Category { get; set; }
        = string.Empty;
}