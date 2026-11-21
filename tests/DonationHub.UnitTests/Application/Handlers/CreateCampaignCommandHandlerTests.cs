using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Features.Campaigns.CreateCampaign;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Entities;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;
using Moq;

namespace DonationHub.UnitTests.Application.Handlers;

/// <summary>
/// Unit tests for CreateCampaignCommandHandler â€” Sprint 2 tests 11 and 12.
/// </summary>
public class CreateCampaignCommandHandlerTests
{
    private readonly Mock<IGenericRepository<Campaign>> _campaignRepoMock = new();
    private readonly Mock<IGenericRepository<Category>> _categoryRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly TimeProvider _timeProvider = TestClock.Create();

    private CreateCampaignCommandHandler CreateHandler() =>
        new(_campaignRepoMock.Object, _categoryRepoMock.Object, _unitOfWorkMock.Object, _timeProvider);

    [Fact]
    public async Task Handle_WhenCategoryDoesNotExist_ReturnsCategoryNotFound_AndNeverSaves()
    {
        // Arrange
        var handler = CreateHandler();
        var categoryId = Guid.NewGuid();
        var command = new CreateCampaignCommand(
            TitleAr: "حملة خيرية",
            TitleEn: "Charity Campaign",
            DescriptionAr: "وصف",
            DescriptionEn: "Desc",
            GoalAmount: 5000m,
            EndDate: TestClock.FixedNowUtc.AddDays(30),
            CategoryId: categoryId,
            CreatedByUserId: Guid.NewGuid());

        // Category repository returns null (category not found)
        _categoryRepoMock
            .Setup(r => r.GetByIdAsync(categoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(CategoryErrors.NotFound.Code);

        // Verify that campaign was never added and SaveChangesAsync was never called
        _campaignRepoMock.Verify(r => r.AddAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenValid_AddsCampaign_AndCallsUnitOfWorkSaveOnce()
    {
        // Arrange
        var handler = CreateHandler();
        var categoryId = Guid.NewGuid();
        var category = Category.Create(categoryId, "تعليم", "Education", TestClock.FixedNowUtc);

        var command = new CreateCampaignCommand(
            TitleAr: "حملة التعليم",
            TitleEn: "Education Campaign",
            DescriptionAr: "وصف عربي",
            DescriptionEn: "English description",
            GoalAmount: 10000m,
            EndDate: TestClock.FixedNowUtc.AddDays(45),
            CategoryId: categoryId,
            CreatedByUserId: Guid.NewGuid());

        _categoryRepoMock
            .Setup(r => r.GetByIdAsync(categoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);

        _campaignRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.TitleEn.Should().Be("Education Campaign");

        // Verify SaveChangesAsync and AddAsync were called exactly once
        _campaignRepoMock.Verify(r => r.AddAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
