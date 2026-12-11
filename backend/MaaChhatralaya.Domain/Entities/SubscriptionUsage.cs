namespace MaaChhatralaya.Domain.Entities;

public sealed class SubscriptionUsage
{
    public int ActiveUsers { get; set; }

    public int Students { get; set; }

    public int Branches { get; set; }

    public int Hostels { get; set; }

    public int ActiveBeds { get; set; }
}
