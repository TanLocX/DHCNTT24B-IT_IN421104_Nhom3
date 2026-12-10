namespace ReMarket.Domain.Entities;

public class ListingReport
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ListingId { get; private set; }
    public Guid ReporterId { get; private set; }
    public string Reason { get; private set; } = "";
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private ListingReport() { }

    public static ListingReport Create(Guid listingId, Guid reporterId, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        return new() { ListingId = listingId, ReporterId = reporterId, Reason = reason.Trim() };
    }
}
