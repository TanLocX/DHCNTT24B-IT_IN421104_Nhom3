using ReMarket.Domain.Enums;

namespace ReMarket.Domain.Entities;

public class Listing
{
    public Guid Id { get; private set; } = Guid.NewGuid(); //ID bài đăng
    public Guid SellerId { get; private set; } //ID người bán
    public Guid CategoryId { get; private set; } //ID danh mục sp
    public string Title { get; private set; } = ""; 
    public string Description { get; private set; } = ""; //Mô tả
    public decimal AskingPrice { get; private set; } //Giá đăng bán
    public ListingCondition Condition { get; private set; } 
    public string PickupLocation { get; private set; } = ""; //Địa điểm giao dịch
    public ListingStatus Status { get; private set; } = ListingStatus.Active; // Mặc định trạng thái là active vì vừa mới đăng bài
    public int ReportCount { get; private set; } // SL báo cáo bài đăng
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow; // Thời gian tạo bài đăng
    public DateTime? UpdatedAt { get; private set; } // Thời gian cập nhật bài đăng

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
