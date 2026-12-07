using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace DonationHub.Infrastructure.Caching;

/// <summary>
/// Single-node In-Memory implementation of ICacheService supporting both absolute and sliding expirations (CMP-09 Stage 1).
/// </summary>
public sealed class MemoryCacheService(
    IMemoryCache memoryCache,
    IOptions<CachingOptions> options) : ICacheService
{
    private readonly TimeSpan _defaultAbsolute = TimeSpan.FromMinutes(options.Value.DefaultExpirationMinutes);
    private readonly TimeSpan _defaultSliding = TimeSpan.FromMinutes(options.Value.SlidingExpirationMinutes);

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var value = memoryCache.TryGetValue(key, out T? cached) ? cached : default;
        return Task.FromResult(value);
    }

    public Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? absoluteExpiration = null,
        TimeSpan? slidingExpiration = null,
        CancellationToken cancellationToken = default)
    {
        var entryOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = absoluteExpiration ?? _defaultAbsolute,
            SlidingExpiration = slidingExpiration ?? _defaultSliding
        };

        memoryCache.Set(key, value, entryOptions);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        memoryCache.Remove(key);
        return Task.CompletedTask;
    }
}
