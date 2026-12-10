using ReMarket.Domain.Enums;

namespace ReMarket.Domain.Entities;

public class Listing
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SellerId { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public decimal AskingPrice { get; private set; }
    public ListingCondition Condition { get; private set; }
    public string PickupLocation { get; private set; } = "";
    public ListingStatus Status { get; private set; } = ListingStatus.Active;
    public int ReportCount { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    private Listing() { }

    public static Listing Create(
        Guid sellerId, Guid categoryId, string title, string description,
        decimal askingPrice, ListingCondition condition, string pickupLocation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(askingPrice);
        return new()
        {
            SellerId = sellerId, CategoryId = categoryId, Title = title.Trim(),
            Description = description.Trim(), AskingPrice = askingPrice,
            Condition = condition, PickupLocation = pickupLocation.Trim()
        };
    }

    public void UpdateDetails(string title, string description, decimal askingPrice,
        ListingCondition condition, string pickupLocation, DateTime utcNow)
    {
        if (Status != ListingStatus.Active) throw new InvalidOperationException("Only active listings can be edited.");
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(askingPrice);
        Title = title.Trim(); Description = description.Trim(); AskingPrice = askingPrice;
        Condition = condition; PickupLocation = pickupLocation.Trim(); UpdatedAt = utcNow;
    }

    public void Reserve()
    {
        if (Status != ListingStatus.Active) throw new InvalidOperationException("Listing must be active to reserve.");
        Status = ListingStatus.Reserved;
    }

    public void CompleteSale()
    {
        if (Status != ListingStatus.Reserved) throw new InvalidOperationException("Listing must be reserved before completing sale.");
        Status = ListingStatus.Sold;
    }

    public void RegisterReport()
    {
        if (Status is not (ListingStatus.Active or ListingStatus.HiddenByReports))
            throw new InvalidOperationException("Only active or hidden listings can be reported.");
        ReportCount++;
        if (ReportCount >= 3) Status = ListingStatus.HiddenByReports;
    }

    public void RestoreByAdmin()
    {
        if (Status != ListingStatus.HiddenByReports) throw new InvalidOperationException("Listing is not hidden by reports.");
        Status = ListingStatus.Active;
    }

    public void Remove()
    {
        if (Status == ListingStatus.Sold) throw new InvalidOperationException("Sold listing cannot be removed.");
        Status = ListingStatus.Removed;
    }
}
