namespace DonationHub.Application.Common.Pagination;

/// <summary>
/// Central pagination bounds and normalization helpers to prevent unbounded queries (CMP-08, SRS §6.8).
/// Default page size is 20, maximum is 50.
/// </summary>
public static class PaginationDefaults
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    public static (int Page, int PageSize) Normalize(int page, int pageSize)
    {
        var normalizedPage = page < 1 ? DefaultPage : page;
        var normalizedPageSize = pageSize switch
        {
            < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => pageSize
        };

        return (normalizedPage, normalizedPageSize);
    }
}
