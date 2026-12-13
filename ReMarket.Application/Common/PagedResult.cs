namespace ReMarket.Application.Common;

public readonly record struct PageRequest(int Page, int PageSize)
{
    public const int MaxPageSize = 100;

    public static PageRequest Of(int page = 1, int pageSize = 20) =>
        new(Math.Max(page, 1), Math.Clamp(pageSize, 1, MaxPageSize));

    public int Skip => (Page - 1) * PageSize;
}

public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
