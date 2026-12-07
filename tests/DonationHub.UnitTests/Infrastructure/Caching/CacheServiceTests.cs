using System.Text;
using DonationHub.Application.Common.Caching;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using DonationHub.Application.Features.Campaigns.DeleteCampaign;
using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Application.Features.Campaigns.GetActiveCampaigns;
using DonationHub.Application.Features.Campaigns.GetCampaignById;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Caching;
using DonationHub.Infrastructure.Persistence;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace DonationHub.UnitTests.Infrastructure.Caching;

public class CacheServiceTests
{
    private static IOptions<CachingOptions> DefaultOptions() =>
        Options.Create(new CachingOptions { DefaultExpirationMinutes = 5, UseRedis = false });

    [Fact]
    public async Task MemoryCacheService_SetsGetsAndRemovesValues()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var cacheService = new MemoryCacheService(memoryCache, DefaultOptions());

        await cacheService.SetAsync("test:key", "hello");
        var fetched = await cacheService.GetAsync<string>("test:key");
        await cacheService.RemoveAsync("test:key");
        var afterRemove = await cacheService.GetAsync<string>("test:key");

        fetched.Should().Be("hello");
        afterRemove.Should().BeNull();
    }

    [Fact]
    public async Task DistributedCacheService_SerializesAndDeserializesValuesViaIDistributedCache()
    {
        var store = new Dictionary<string, byte[]>();
        var distributedMock = new Mock<IDistributedCache>();

        distributedMock
            .Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
            .Callback<string, byte[], DistributedCacheEntryOptions, CancellationToken>((k, v, _, _) => store[k] = v)
            .Returns(Task.CompletedTask);

        distributedMock
            .Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string k, CancellationToken _) => store.TryGetValue(k, out var bytes) ? bytes : null);

        var service = new DistributedCacheService(
            distributedMock.Object,
            DefaultOptions(),
            Mock.Of<ILogger<DistributedCacheService>>());

        var dto = new CampaignPublicDto { Id = Guid.NewGuid(), Title = "Water Relief", GoalAmount = 1000m };
        await service.SetAsync("campaigns:1:en", dto);
        var loaded = await service.GetAsync<CampaignPublicDto>("campaigns:1:en");

        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(dto.Id);
        loaded.Title.Should().Be("Water Relief");
    }

    [Fact]
    public async Task GetCampaignById_UsesLanguageAwareCacheKeysAndReturnsCachedValueOnHit()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new AppDbContext(options);

        var campaign = Campaign.Create(
            Guid.NewGuid(),
            "حملة مياه",
            "Water Campaign",
            "وصف عربي",
            "English description",
            1000m,
            TestClock.FixedNowUtc.AddDays(30),
            Guid.NewGuid(),
            Guid.NewGuid(),
            TestClock.FixedNowUtc);

        context.Campaigns.Add(campaign);
        await context.SaveChangesAsync();

        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var cacheService = new MemoryCacheService(memoryCache, DefaultOptions());
        var handler = new GetCampaignByIdQueryHandler(context, TestClock.Create(), cacheService);

        var enResult = await handler.Handle(new GetCampaignByIdQuery(campaign.Id, "en"), CancellationToken.None);
        var arResult = await handler.Handle(new GetCampaignByIdQuery(campaign.Id, "ar"), CancellationToken.None);

        enResult.IsSuccess.Should().BeTrue();
        arResult.IsSuccess.Should().BeTrue();
        enResult.Value.Title.Should().Be("Water Campaign");
        arResult.Value.Title.Should().Be("حملة مياه");

        // Verify both language keys are cached independently
        (await cacheService.GetAsync<CampaignPublicDto>(CacheKeys.CampaignById(campaign.Id, isArabic: false))).Should().NotBeNull();
        (await cacheService.GetAsync<CampaignPublicDto>(CacheKeys.CampaignById(campaign.Id, isArabic: true))).Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteCampaign_InvalidatesBothArabicAndEnglishCacheKeys()
    {
        var campaign = Campaign.Create(
            Guid.NewGuid(),
            "حملة",
            "Campaign",
            "وصف",
            "Desc",
            500m,
            TestClock.FixedNowUtc.AddDays(10),
            Guid.NewGuid(),
            Guid.NewGuid(),
            TestClock.FixedNowUtc);

        var repoMock = new Mock<IGenericRepository<Campaign>>();
        var uowMock = new Mock<IUnitOfWork>();
        var authMock = new Mock<ICampaignAuthorizationService>();
        var cacheMock = new Mock<ICacheService>();

        repoMock.Setup(r => r.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
        authMock.Setup(a => a.CanManageCampaignAsync(campaign, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var handler = new DeleteCampaignCommandHandler(repoMock.Object, uowMock.Object, authMock.Object, cacheMock.Object);
        var result = await handler.Handle(new DeleteCampaignCommand(campaign.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        cacheMock.Verify(c => c.RemoveAsync(CacheKeys.CampaignById(campaign.Id, true), It.IsAny<CancellationToken>()), Times.Once);
        cacheMock.Verify(c => c.RemoveAsync(CacheKeys.CampaignById(campaign.Id, false), It.IsAny<CancellationToken>()), Times.Once);
        cacheMock.Verify(c => c.SetAsync("campaigns:list:version", It.IsAny<string>(), It.IsAny<TimeSpan?>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetActiveCampaigns_CachesListByLanguageAndInvalidatesWhenVersionBumps()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new AppDbContext(options);

        var c1 = Campaign.Create(
            Guid.NewGuid(), "حملة 1", "Campaign 1", "وصف", "Desc",
            1000m, TestClock.FixedNowUtc.AddDays(20), Guid.NewGuid(), Guid.NewGuid(), TestClock.FixedNowUtc);
        context.Campaigns.Add(c1);
        await context.SaveChangesAsync();

        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var cacheService = new MemoryCacheService(memoryCache, DefaultOptions());
        var handler = new GetActiveCampaignsQueryHandler(context, TestClock.Create(), cacheService);

        var first = await handler.Handle(new GetActiveCampaignsQuery("en"), CancellationToken.None);
        first.Value.TotalCount.Should().Be(1);

        // Add second campaign directly to DB; cached list still returns 1 until invalidated
        var c2 = Campaign.Create(
            Guid.NewGuid(), "حملة 2", "Campaign 2", "وصف", "Desc",
            2000m, TestClock.FixedNowUtc.AddDays(25), Guid.NewGuid(), Guid.NewGuid(), TestClock.FixedNowUtc);
        context.Campaigns.Add(c2);
        await context.SaveChangesAsync();

        var stillCached = await handler.Handle(new GetActiveCampaignsQuery("en"), CancellationToken.None);
        stillCached.Value.TotalCount.Should().Be(1);

        // Bump version -> immediate invalidation of all list pages
        await CacheKeys.InvalidateCampaignsListAsync(cacheService);

        var refreshed = await handler.Handle(new GetActiveCampaignsQuery("en"), CancellationToken.None);
        refreshed.Value.TotalCount.Should().Be(2);
    }
}
