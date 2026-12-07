using DonationHub.Application.Common.Interfaces;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Common.Caching;

/// <summary>
/// Centralized language-aware, query-parameterized cache keys and version-token invalidation helpers (CMP-09, CMP-11).
/// </summary>
public static class CacheKeys
{
    private const string CampaignsVersionKey = "campaigns:list:version";
    private const string CategoriesVersionKey = "categories:list:version";

    public static string CampaignById(Guid id, bool isArabic) =>
        $"campaigns:{id}:{(isArabic ? "ar" : "en")}";

    public static string CategoryById(Guid id, bool isArabic) =>
        $"categories:{id}:{(isArabic ? "ar" : "en")}";

    public static string CampaignsList(
        string version,
        bool isArabic,
        int page,
        int pageSize,
        Guid? categoryId,
        CampaignStatus? status,
        string? search,
        string? sortBy,
        string? sortDirection) =>
        $"campaigns:list:v={version}:{(isArabic ? "ar" : "en")}:page={page}:size={pageSize}:cat={categoryId?.ToString() ?? "all"}:status={status?.ToString() ?? "active"}:search={search?.Trim().ToLowerInvariant() ?? ""}:sort={sortBy?.Trim().ToLowerInvariant() ?? ""}:{sortDirection?.Trim().ToLowerInvariant() ?? ""}";

    public static string SuccessStoriesList(
        string version,
        bool isArabic,
        int page,
        int pageSize,
        Guid? categoryId,
        string? search,
        string? sortBy,
        string? sortDirection) =>
        $"campaigns:success:v={version}:{(isArabic ? "ar" : "en")}:page={page}:size={pageSize}:cat={categoryId?.ToString() ?? "all"}:search={search?.Trim().ToLowerInvariant() ?? ""}:sort={sortBy?.Trim().ToLowerInvariant() ?? ""}:{sortDirection?.Trim().ToLowerInvariant() ?? ""}";

    public static string CategoriesList(
        string version,
        bool isArabic,
        int page,
        int pageSize,
        string? search,
        string? sortDirection) =>
        $"categories:list:v={version}:{(isArabic ? "ar" : "en")}:page={page}:size={pageSize}:search={search?.Trim().ToLowerInvariant() ?? ""}:sort={sortDirection?.Trim().ToLowerInvariant() ?? ""}";

    public static async Task<string> GetCampaignsListVersionAsync(
        ICacheService? cache,
        CancellationToken cancellationToken = default)
    {
        if (cache is null)
        {
            return "1";
        }

        var version = await cache.GetAsync<string>(CampaignsVersionKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(version))
        {
            return version;
        }

        version = Guid.NewGuid().ToString("N");
        await cache.SetAsync(CampaignsVersionKey, version, TimeSpan.FromHours(24), null, cancellationToken);
        return version;
    }

    public static async Task<string> GetCategoriesListVersionAsync(
        ICacheService? cache,
        CancellationToken cancellationToken = default)
    {
        if (cache is null)
        {
            return "1";
        }

        var version = await cache.GetAsync<string>(CategoriesVersionKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(version))
        {
            return version;
        }

        version = Guid.NewGuid().ToString("N");
        await cache.SetAsync(CategoriesVersionKey, version, TimeSpan.FromHours(24), null, cancellationToken);
        return version;
    }

    public static async Task InvalidateCampaignsListAsync(
        ICacheService? cache,
        CancellationToken cancellationToken = default)
    {
        if (cache is null)
        {
            return;
        }

        await cache.SetAsync(CampaignsVersionKey, Guid.NewGuid().ToString("N"), TimeSpan.FromHours(24), null, cancellationToken);
    }

    public static async Task InvalidateCategoriesListAsync(
        ICacheService? cache,
        CancellationToken cancellationToken = default)
    {
        if (cache is null)
        {
            return;
        }

        await cache.SetAsync(CategoriesVersionKey, Guid.NewGuid().ToString("N"), TimeSpan.FromHours(24), null, cancellationToken);
    }

    public static async Task InvalidateCampaignAsync(
        ICacheService? cache,
        Guid campaignId,
        CancellationToken cancellationToken = default)
    {
        if (cache is null)
        {
            return;
        }

        await cache.RemoveAsync(CampaignById(campaignId, isArabic: true), cancellationToken);
        await cache.RemoveAsync(CampaignById(campaignId, isArabic: false), cancellationToken);
        await InvalidateCampaignsListAsync(cache, cancellationToken);
    }

    public static async Task InvalidateCategoryAsync(
        ICacheService? cache,
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        if (cache is null)
        {
            return;
        }

        await cache.RemoveAsync(CategoryById(categoryId, isArabic: true), cancellationToken);
        await cache.RemoveAsync(CategoryById(categoryId, isArabic: false), cancellationToken);
        await InvalidateCategoriesListAsync(cache, cancellationToken);
    }
}
