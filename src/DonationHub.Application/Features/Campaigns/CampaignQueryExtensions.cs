using DonationHub.Domain.Entities;

namespace DonationHub.Application.Features.Campaigns;

/// <summary>
/// Shared database-level filtering and deterministic whitelist sorting helpers for campaign queries (CMP-08).
/// </summary>
internal static class CampaignQueryExtensions
{
    public static IQueryable<Campaign> ApplyCampaignFilters(
        this IQueryable<Campaign> query,
        Guid? categoryId,
        string? search,
        bool? isArabic = null)
    {
        if (categoryId.HasValue)
        {
            query = query.Where(c => c.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = isArabic switch
            {
                true => query.Where(c => c.TitleAr.ToLower().Contains(term)),
                false => query.Where(c => c.TitleEn.ToLower().Contains(term)),
                null => query.Where(c =>
                    c.TitleAr.ToLower().Contains(term) ||
                    c.TitleEn.ToLower().Contains(term))
            };
        }

        return query;
    }

    public static IQueryable<Campaign> ApplyCampaignSorting(
        this IQueryable<Campaign> query,
        string? sortBy,
        string? sortDirection,
        string defaultSortBy = "enddate",
        bool defaultDescending = false)
    {
        var effectiveSortBy = string.IsNullOrWhiteSpace(sortBy)
            ? defaultSortBy
            : sortBy.Trim().ToLowerInvariant();

        var isDescending = string.IsNullOrWhiteSpace(sortDirection)
            ? defaultDescending
            : string.Equals(sortDirection.Trim(), "desc", StringComparison.OrdinalIgnoreCase);

        return (effectiveSortBy, isDescending) switch
        {
            ("goalamount", true) => query.OrderByDescending(c => c.GoalAmount).ThenBy(c => c.Id),
            ("goalamount", false) => query.OrderBy(c => c.GoalAmount).ThenBy(c => c.Id),
            ("raisedamount", true) => query.OrderByDescending(c => c.RaisedAmount).ThenBy(c => c.Id),
            ("raisedamount", false) => query.OrderBy(c => c.RaisedAmount).ThenBy(c => c.Id),
            ("createdat", true) => query.OrderByDescending(c => c.CreatedAt).ThenBy(c => c.Id),
            ("createdat", false) => query.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id),
            ("updatedat", true) => query.OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt).ThenBy(c => c.Id),
            ("updatedat", false) => query.OrderBy(c => c.UpdatedAt ?? c.CreatedAt).ThenBy(c => c.Id),
            ("enddate", true) => query.OrderByDescending(c => c.EndDate).ThenBy(c => c.Id),
            ("enddate", false) => query.OrderBy(c => c.EndDate).ThenBy(c => c.Id),
            _ when defaultDescending => query.OrderByDescending(c => c.CreatedAt).ThenBy(c => c.Id),
            _ => query.OrderBy(c => c.EndDate).ThenBy(c => c.Id)
        };
    }
}
