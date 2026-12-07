using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Campaigns.GetActiveCampaigns;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Persistence;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.UnitTests.Application.Common;

public class PagedListTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static Campaign CreateCampaign(
        string titleEn,
        decimal goalAmount,
        Guid categoryId,
        int daysUntilEnd = 30) =>
        Campaign.Create(
            Guid.NewGuid(),
            "حملة",
            titleEn,
            "وصف",
            "Description",
            goalAmount,
            TestClock.FixedNowUtc.AddDays(daysUntilEnd),
            categoryId,
            Guid.NewGuid(),
            TestClock.FixedNowUtc);

    [Theory]
    [InlineData(0, 20, 1, 20)]
    [InlineData(-3, 0, 1, 20)]
    [InlineData(2, 200, 2, 50)]
    public void Normalize_ClampsInvalidPageAndPageSize(
        int inputPage,
        int inputPageSize,
        int expectedPage,
        int expectedPageSize)
    {
        var (page, pageSize) = PaginationDefaults.Normalize(inputPage, inputPageSize);

        page.Should().Be(expectedPage);
        pageSize.Should().Be(expectedPageSize);
    }

    [Fact]
    public async Task CreateAsync_ComputesMetadataAndSlicesAtDatabaseLevel()
    {
        using var context = CreateInMemoryDbContext();
        var categoryId = Guid.NewGuid();
        for (var i = 1; i <= 15; i++)
        {
            context.Campaigns.Add(CreateCampaign($"Campaign {i:D2}", i * 100m, categoryId));
        }
        await context.SaveChangesAsync();

        var paged = await PagedList<Campaign>.CreateAsync(
            context.Campaigns.AsNoTracking().OrderBy(c => c.GoalAmount).ThenBy(c => c.Id),
            page: 2,
            pageSize: 6);

        paged.Page.Should().Be(2);
        paged.PageSize.Should().Be(6);
        paged.TotalCount.Should().Be(15);
        paged.TotalPages.Should().Be(3);
        paged.HasPreviousPage.Should().BeTrue();
        paged.HasNextPage.Should().BeTrue();
        paged.Items.Should().HaveCount(6);
        paged.Items[0].GoalAmount.Should().Be(700m);
    }

    [Fact]
    public async Task GetActiveCampaigns_AppliesFilteringWhitelistSortingAndPagination()
    {
        using var context = CreateInMemoryDbContext();
        var targetCategory = Guid.NewGuid();
        var otherCategory = Guid.NewGuid();

        context.Campaigns.AddRange(
            CreateCampaign("Water Relief A", 1000m, targetCategory, 10),
            CreateCampaign("Water Relief B", 5000m, targetCategory, 20),
            CreateCampaign("Education Drive", 3000m, targetCategory, 15),
            CreateCampaign("Water Other Cat", 2000m, otherCategory, 12));
        await context.SaveChangesAsync();

        var handler = new GetActiveCampaignsQueryHandler(context, TestClock.Create());
        var result = await handler.Handle(
            new GetActiveCampaignsQuery(
                AcceptLanguage: "en",
                Page: 1,
                PageSize: 10,
                CategoryId: targetCategory,
                Search: "water",
                SortBy: "goalAmount",
                SortDirection: "desc"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalCount.Should().Be(2);
        result.Value.Items.Select(x => x.Title).Should().ContainInOrder("Water Relief B", "Water Relief A");
    }
}
