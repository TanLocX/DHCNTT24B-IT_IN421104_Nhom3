namespace ReMarket.Domain.Enums;

// Cond của sp
public enum ListingCondition { New, LikeNew, Good, Fair }

// vòng đời/trạng thái của bài đăng
public enum ListingStatus { 
                    Active, 
                    HiddenByReports, 
                    Reserved, 
                    Sold, 
                    Removed 
}

// vòng đời trả giá
public enum OfferStatus { Pending, Accepted, Rejected, Withdrawn }
