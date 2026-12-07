using System.Security.Claims;
using DonationHub.Api.Authorization;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Features.Campaigns.DeleteCampaign;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Entities;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Moq;

namespace DonationHub.UnitTests.Api.Authorization;

public class CampaignOwnershipHandlerTests
{
    private static Campaign CreateCampaignOwnedBy(Guid ownerId) =>
        Campaign.Create(
            Guid.NewGuid(),
            "حملة اختبار",
            "Test Campaign",
            "وصف عربي",
            "English description",
            5000m,
            TestClock.FixedNowUtc.AddDays(30),
            Guid.NewGuid(),
            ownerId,
            TestClock.FixedNowUtc);

    private static ClaimsPrincipal CreatePrincipal(Guid userId, params string[] roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsAdmin_SucceedsEvenForAnotherUsersCampaign()
    {
        var handler = new CampaignOwnershipHandler();
        var requirement = new CampaignOwnershipRequirement();
        var campaign = CreateCampaignOwnedBy(Guid.NewGuid());
        var adminUser = CreatePrincipal(Guid.NewGuid(), "Admin");
        var context = new AuthorizationHandlerContext([requirement], adminUser, campaign);

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeTrue();
    }

    [Fact]
    public async Task HandleAsync_WhenCampaignManagerOwnsCampaign_Succeeds()
    {
        var ownerId = Guid.NewGuid();
        var handler = new CampaignOwnershipHandler();
        var requirement = new CampaignOwnershipRequirement();
        var campaign = CreateCampaignOwnedBy(ownerId);
        var managerUser = CreatePrincipal(ownerId, "CampaignManager");
        var context = new AuthorizationHandlerContext([requirement], managerUser, campaign);

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeTrue();
    }

    [Fact]
    public async Task HandleAsync_WhenCampaignManagerDoesNotOwnCampaign_DoesNotSucceed()
    {
        var handler = new CampaignOwnershipHandler();
        var requirement = new CampaignOwnershipRequirement();
        var campaign = CreateCampaignOwnedBy(Guid.NewGuid());
        var otherManager = CreatePrincipal(Guid.NewGuid(), "CampaignManager");
        var context = new AuthorizationHandlerContext([requirement], otherManager, campaign);

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsDonorEvenWithMatchingId_DoesNotSucceed()
    {
        var userId = Guid.NewGuid();
        var handler = new CampaignOwnershipHandler();
        var requirement = new CampaignOwnershipRequirement();
        var campaign = CreateCampaignOwnedBy(userId);
        var donorUser = CreatePrincipal(userId, "Donor");
        var context = new AuthorizationHandlerContext([requirement], donorUser, campaign);

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteCampaignHandler_WhenUserNotAuthorized_ReturnsNotFoundToPreventIdor()
    {
        var campaign = CreateCampaignOwnedBy(Guid.NewGuid());
        var repoMock = new Mock<IGenericRepository<Campaign>>();
        var unitOfWorkMock = new Mock<IUnitOfWork>();
        var authMock = new Mock<ICampaignAuthorizationService>();

        repoMock.Setup(r => r.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campaign);
        authMock.Setup(a => a.CanManageCampaignAsync(campaign, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new DeleteCampaignCommandHandler(repoMock.Object, unitOfWorkMock.Object, authMock.Object);

        var result = await handler.Handle(new DeleteCampaignCommand(campaign.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(CampaignErrors.NotFound.Code);
        repoMock.Verify(r => r.Delete(It.IsAny<Campaign>()), Times.Never);
    }
}
