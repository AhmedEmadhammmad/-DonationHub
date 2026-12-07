using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Features.Campaigns.GetCampaignByIdForAdmin;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Persistence;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DonationHub.UnitTests.Application.Handlers;

/// <summary>
/// Unit tests for GetCampaignByIdForAdminQueryHandler (Admin RowVersion & bilingual retrieval).
/// </summary>
public class GetCampaignByIdForAdminQueryHandlerTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static ICampaignAuthorizationService CreateAllowAllAuth()
    {
        var mock = new Mock<ICampaignAuthorizationService>();
        mock.Setup(a => a.CanManageCampaignAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        return mock.Object;
    }

    [Fact]
    public async Task Handle_WhenCampaignExists_ReturnsAdminDtoWithBilingualFieldsAndRowVersion()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var campaign = CampaignFactory.Create(goalAmount: 5000m);
        context.Campaigns.Add(campaign);
        await context.SaveChangesAsync();

        var handler = new GetCampaignByIdForAdminQueryHandler(context, CreateAllowAllAuth());

        // Act
        var result = await handler.Handle(new GetCampaignByIdForAdminQuery(campaign.Id), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(campaign.Id);
        result.Value.TitleAr.Should().Be(CampaignFactory.TitleAr);
        result.Value.TitleEn.Should().Be(CampaignFactory.TitleEn);
        result.Value.RowVersion.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WhenCampaignDoesNotExist_ReturnsCampaignNotFound()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var handler = new GetCampaignByIdForAdminQueryHandler(context, CreateAllowAllAuth());

        // Act
        var result = await handler.Handle(new GetCampaignByIdForAdminQuery(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(CampaignErrors.NotFound.Code);
    }
}
