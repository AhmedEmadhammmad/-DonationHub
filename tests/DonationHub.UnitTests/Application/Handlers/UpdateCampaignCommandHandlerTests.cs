using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Features.Campaigns.UpdateCampaign;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Entities;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DonationHub.UnitTests.Application.Handlers;

/// <summary>
/// Unit tests for UpdateCampaignCommandHandler â€” Sprint 2 tests 13 and 14.
/// </summary>
public class UpdateCampaignCommandHandlerTests
{
    private readonly Mock<IGenericRepository<Campaign>> _campaignRepoMock = new();
    private readonly Mock<IGenericRepository<Category>> _categoryRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<ICampaignAuthorizationService> _campaignAuthMock = new();
    private readonly TimeProvider _timeProvider = TestClock.Create();

    public UpdateCampaignCommandHandlerTests()
    {
        _campaignAuthMock
            .Setup(a => a.CanManageCampaignAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    private UpdateCampaignCommandHandler CreateHandler() =>
        new(_campaignRepoMock.Object, _categoryRepoMock.Object, _unitOfWorkMock.Object, _timeProvider, _campaignAuthMock.Object);

    [Fact]
    public async Task Handle_WhenCampaignDoesNotExist_ReturnsCampaignNotFound()
    {
        // Arrange
        var handler = CreateHandler();
        var unknownId = Guid.NewGuid();
        var command = new UpdateCampaignCommand(
            Id: unknownId,
            TitleAr: "عنوان جديد",
            TitleEn: "New Title",
            DescriptionAr: "وصف جديد",
            DescriptionEn: "New Description",
            GoalAmount: 5000m,
            EndDate: TestClock.FixedNowUtc.AddDays(30),
            CategoryId: Guid.NewGuid(),
            RowVersion: Convert.ToBase64String(new byte[] { 1, 2, 3 }));

        _campaignRepoMock
            .Setup(r => r.GetByIdAsync(unknownId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campaign?)null);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(CampaignErrors.NotFound.Code);
    }

    [Fact]
    public async Task Handle_WhenDbUpdateConcurrencyExceptionOccurs_MapsToConcurrencyConflict()
    {
        // Arrange
        var handler = CreateHandler();
        var campaign = CampaignFactory.Create(goalAmount: 2000m);
        var category = Category.Create(campaign.CategoryId, "عام", "General", TestClock.FixedNowUtc);

        var command = new UpdateCampaignCommand(
            Id: campaign.Id,
            TitleAr: "تحديث العنوان",
            TitleEn: "Updated Title",
            DescriptionAr: "تحديث الوصف",
            DescriptionEn: "Updated Description",
            GoalAmount: 3000m,
            EndDate: TestClock.FixedNowUtc.AddDays(40),
            CategoryId: campaign.CategoryId,
            RowVersion: Convert.ToBase64String(campaign.RowVersion));

        _campaignRepoMock
            .Setup(r => r.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campaign);

        _categoryRepoMock
            .Setup(r => r.GetByIdAsync(campaign.CategoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);

        // Simulate concurrent modification triggering DbUpdateConcurrencyException
        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException("Concurrency conflict simulated"));

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(CampaignErrors.ConcurrencyConflict.Code);
    }
}
