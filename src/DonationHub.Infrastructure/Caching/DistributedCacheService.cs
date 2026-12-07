using System.Text.Json;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DonationHub.Infrastructure.Caching;

/// <summary>
/// Redis-backed distributed implementation of ICacheService with absolute + sliding expirations and graceful fallback (CMP-09 Stage 2).
/// </summary>
public sealed class DistributedCacheService(
    IDistributedCache distributedCache,
    IOptions<CachingOptions> options,
    ILogger<DistributedCacheService> logger) : ICacheService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly TimeSpan _defaultAbsolute = TimeSpan.FromMinutes(options.Value.DefaultExpirationMinutes);
    private readonly TimeSpan _defaultSliding = TimeSpan.FromMinutes(options.Value.SlidingExpirationMinutes);

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = await distributedCache.GetStringAsync(key, cancellationToken);
            return string.IsNullOrWhiteSpace(payload)
                ? default
                : JsonSerializer.Deserialize<T>(payload, SerializerOptions);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Distributed cache read failed for key '{CacheKey}'. Falling back to database.", key);
            return default;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? absoluteExpiration = null,
        TimeSpan? slidingExpiration = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = JsonSerializer.Serialize(value, SerializerOptions);
            var entryOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = absoluteExpiration ?? _defaultAbsolute,
                SlidingExpiration = slidingExpiration ?? _defaultSliding
            };

            await distributedCache.SetStringAsync(key, payload, entryOptions, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Distributed cache write failed for key '{CacheKey}'.", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await distributedCache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Distributed cache removal failed for key '{CacheKey}'.", key);
        }
    }
}
