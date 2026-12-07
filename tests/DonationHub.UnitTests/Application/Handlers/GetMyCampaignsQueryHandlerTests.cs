using DonationHub.Application.Features.Campaigns.GetMyCampaigns;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Persistence;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.UnitTests.Application.Handlers;

public class GetMyCampaignsQueryHandlerTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static Campaign CreateCampaign(Guid ownerId, string titleEn) =>
        Campaign.Create(
            Guid.NewGuid(),
            "حملة",
            titleEn,
            "وصف",
            "Description",
            1000m,
            TestClock.FixedNowUtc.AddDays(30),
            Guid.NewGuid(),
            ownerId,
            TestClock.FixedNowUtc);

    [Fact]
    public async Task Handle_ReturnsOnlyCampaignsCreatedByCurrentUserAcrossStatuses()
    {
        using var context = CreateInMemoryDbContext();
        var managerId = Guid.NewGuid();
        var otherManagerId = Guid.NewGuid();

        var ownActive = CreateCampaign(managerId, "My Active");
        var ownExpired = CreateCampaign(managerId, "My Expired");
        ownExpired.Expire(TestClock.FixedNowUtc.AddDays(31));
        var otherCampaign = CreateCampaign(otherManagerId, "Other Campaign");

        context.Campaigns.AddRange(ownActive, ownExpired, otherCampaign);
        await context.SaveChangesAsync();

        var handler = new GetMyCampaignsQueryHandler(context);
        var result = await handler.Handle(new GetMyCampaignsQuery(managerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalCount.Should().Be(2);
        result.Value.Items.Should().HaveCount(2);
        result.Value.Items.Select(c => c.Id).Should().BeEquivalentTo([ownActive.Id, ownExpired.Id]);
    }
}
