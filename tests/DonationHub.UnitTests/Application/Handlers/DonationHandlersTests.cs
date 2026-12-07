using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using DonationHub.Application.Features.Donations.ConfirmDonation;
using DonationHub.Application.Features.Donations.CreateDonation;
using DonationHub.Application.Features.Donations.FailDonation;
using DonationHub.Application.Features.Donations.GetAdminDonations;
using DonationHub.Application.Features.Donations.GetCampaignDonations;
using DonationHub.Application.Features.Donations.GetDonationById;
using DonationHub.Application.Features.Donations.GetMyDonations;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using DonationHub.Infrastructure.Persistence;
using DonationHub.Infrastructure.Persistence.Repositories;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace DonationHub.UnitTests.Application.Handlers;

public class DonationHandlersTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new AppDbContext(options);
    }

    private static IOptions<DonationOptions> DefaultDonationOptions() =>
        Options.Create(new DonationOptions
        {
            MinAmount = 1.00m,
            MaxAmount = 10000.00m,
            PendingTimeoutMinutes = 30,
            DefaultCurrency = "USD"
        });

    private static Campaign CreateCampaign(
        decimal goalAmount = 1000m,
        int daysUntilEnd = 30,
        Guid? ownerId = null) =>
        Campaign.Create(
            Guid.NewGuid(),
            "حملة تبرع",
            "Donation Campaign",
            "وصف عربي",
            "English description",
            goalAmount,
            TestClock.FixedNowUtc.AddDays(daysUntilEnd),
            Guid.NewGuid(),
            ownerId ?? Guid.NewGuid(),
            TestClock.FixedNowUtc);

    [Fact]
    public async Task CreateDonation_WhenCampaignActiveAndAmountValid_CreatesPendingDonation()
    {
        var campaign = CreateCampaign();
        var campaignRepo = new Mock<IGenericRepository<Campaign>>();
        var donationRepo = new Mock<IGenericRepository<Donation>>();
        var uow = new Mock<IUnitOfWork>();

        campaignRepo.Setup(r => r.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campaign);

        var handler = new CreateDonationCommandHandler(
            campaignRepo.Object,
            donationRepo.Object,
            uow.Object,
            TestClock.Create(),
            DefaultDonationOptions());

        var result = await handler.Handle(
            new CreateDonationCommand(campaign.Id, Guid.NewGuid(), 250.50m),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Amount.Should().Be(250.50m);
        result.Value.Status.Should().Be(DonationStatus.Pending.ToString());
        result.Value.ReceiptNumber.Should().BeNull();
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(0.50)]
    [InlineData(10000.01)]
    public async Task CreateDonation_WhenAmountOutOfRange_ReturnsAmountOutOfRange(decimal invalidAmount)
    {
        var handler = new CreateDonationCommandHandler(
            new Mock<IGenericRepository<Campaign>>().Object,
            new Mock<IGenericRepository<Donation>>().Object,
            new Mock<IUnitOfWork>().Object,
            TestClock.Create(),
            DefaultDonationOptions());

        var result = await handler.Handle(
            new CreateDonationCommand(Guid.NewGuid(), Guid.NewGuid(), invalidAmount),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(DonationErrors.AmountOutOfRange.Code);
    }

    [Fact]
    public async Task CreateDonation_WhenCampaignIsExpired_ReturnsCampaignNotActive()
    {
        var campaign = CreateCampaign(daysUntilEnd: 1);
        var campaignRepo = new Mock<IGenericRepository<Campaign>>();
        campaignRepo.Setup(r => r.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campaign);

        var futureClock = TestClock.Create(TestClock.FixedNowUtc.AddDays(5));
        var handler = new CreateDonationCommandHandler(
            campaignRepo.Object,
            new Mock<IGenericRepository<Donation>>().Object,
            new Mock<IUnitOfWork>().Object,
            futureClock,
            DefaultDonationOptions());

        var result = await handler.Handle(
            new CreateDonationCommand(campaign.Id, Guid.NewGuid(), 100m),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(CampaignErrors.NotActive.Code);
    }

    [Fact]
    public async Task ConfirmDonation_AtomicallyMarksSucceededGeneratesReceiptAndIncrementsRaisedAmount()
    {
        using var context = CreateInMemoryDbContext();
        var campaign = CreateCampaign(goalAmount: 1000m);
        var donation = Donation.Create(Guid.NewGuid(), campaign.Id, Guid.NewGuid(), 250m, TestClock.FixedNowUtc);

        var donationRepo = new Mock<IGenericRepository<Donation>>();
        var campaignRepo = new Mock<IGenericRepository<Campaign>>();
        var uow = new Mock<IUnitOfWork>();
        var logger = new Mock<ILogger<ConfirmDonationCommandHandler>>();

        donationRepo.Setup(r => r.GetByIdAsync(donation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(donation);
        campaignRepo.Setup(r => r.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campaign);

        var handler = new ConfirmDonationCommandHandler(
            donationRepo.Object,
            campaignRepo.Object,
            context,
            uow.Object,
            TestClock.Create(),
            DefaultDonationOptions(),
            logger.Object);

        var result = await handler.Handle(new ConfirmDonationCommand(donation.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(DonationStatus.Succeeded.ToString());
        result.Value.ReceiptNumber.Should().MatchRegex(@"^DN-\d{4}-\d{6}$");
        campaign.RaisedAmount.Should().Be(250m);
        campaign.Status.Should().Be(CampaignStatus.Active);
        uow.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConfirmDonation_WhenRaisedReachesGoal_AutoCompletesCampaign()
    {
        using var context = CreateInMemoryDbContext();
        var campaign = CreateCampaign(goalAmount: 500m);
        var donation = Donation.Create(Guid.NewGuid(), campaign.Id, Guid.NewGuid(), 500m, TestClock.FixedNowUtc);

        var donationRepo = new Mock<IGenericRepository<Donation>>();
        var campaignRepo = new Mock<IGenericRepository<Campaign>>();
        var uow = new Mock<IUnitOfWork>();

        donationRepo.Setup(r => r.GetByIdAsync(donation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(donation);
        campaignRepo.Setup(r => r.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campaign);

        var handler = new ConfirmDonationCommandHandler(
            donationRepo.Object,
            campaignRepo.Object,
            context,
            uow.Object,
            TestClock.Create(),
            DefaultDonationOptions(),
            Mock.Of<ILogger<ConfirmDonationCommandHandler>>());

        var result = await handler.Handle(new ConfirmDonationCommand(donation.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        campaign.RaisedAmount.Should().Be(500m);
        campaign.Status.Should().Be(CampaignStatus.Completed);
    }

    [Fact]
    public async Task ConfirmDonation_WhenAlreadySucceeded_ReturnsInvalidStateAndRollsBack()
    {
        using var context = CreateInMemoryDbContext();
        var donation = Donation.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m, TestClock.FixedNowUtc);
        donation.MarkAsSucceeded("DN-2026-000001", TestClock.FixedNowUtc);

        var donationRepo = new Mock<IGenericRepository<Donation>>();
        var uow = new Mock<IUnitOfWork>();
        donationRepo.Setup(r => r.GetByIdAsync(donation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(donation);

        var handler = new ConfirmDonationCommandHandler(
            donationRepo.Object,
            new Mock<IGenericRepository<Campaign>>().Object,
            context,
            uow.Object,
            TestClock.Create(),
            DefaultDonationOptions(),
            Mock.Of<ILogger<ConfirmDonationCommandHandler>>());

        var result = await handler.Handle(new ConfirmDonationCommand(donation.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(DonationErrors.InvalidState.Code);
        uow.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmDonation_WhenLatePaymentArrives_LogsWarningAndStillCommitsFunds()
    {
        using var context = CreateInMemoryDbContext();
        var campaign = CreateCampaign(goalAmount: 1000m, daysUntilEnd: 1);
        var donation = Donation.Create(Guid.NewGuid(), campaign.Id, Guid.NewGuid(), 150m, TestClock.FixedNowUtc);

        var donationRepo = new Mock<IGenericRepository<Donation>>();
        var campaignRepo = new Mock<IGenericRepository<Campaign>>();
        var uow = new Mock<IUnitOfWork>();
        var loggerMock = new Mock<ILogger<ConfirmDonationCommandHandler>>();

        donationRepo.Setup(r => r.GetByIdAsync(donation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(donation);
        campaignRepo.Setup(r => r.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campaign);

        // 2 hours later -> exceeds PendingTimeoutMinutes (30)
        var lateClock = TestClock.Create(TestClock.FixedNowUtc.AddHours(2));
        var handler = new ConfirmDonationCommandHandler(
            donationRepo.Object,
            campaignRepo.Object,
            context,
            uow.Object,
            lateClock,
            DefaultDonationOptions(),
            loggerMock.Object);

        var result = await handler.Handle(new ConfirmDonationCommand(donation.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        campaign.RaisedAmount.Should().Be(150m);
        loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("Late payment")),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConfirmDonation_WhenConcurrencyConflictOccursOnce_RetriesAndSucceeds()
    {
        using var context = CreateInMemoryDbContext();
        var campaign = CreateCampaign(goalAmount: 1000m);
        var donation = Donation.Create(Guid.NewGuid(), campaign.Id, Guid.NewGuid(), 100m, TestClock.FixedNowUtc);

        var donationRepo = new Mock<IGenericRepository<Donation>>();
        var campaignRepo = new Mock<IGenericRepository<Campaign>>();
        var uow = new Mock<IUnitOfWork>();

        // Reload fresh pending donation on second attempt
        var secondDonation = Donation.Create(donation.Id, campaign.Id, donation.DonorUserId, 100m, TestClock.FixedNowUtc);
        var secondCampaign = CreateCampaign(goalAmount: 1000m);

        donationRepo.SetupSequence(r => r.GetByIdAsync(donation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(donation)
            .ReturnsAsync(secondDonation);
        campaignRepo.SetupSequence(r => r.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campaign)
            .ReturnsAsync(secondCampaign);

        uow.SetupSequence(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException("Concurrent donation"))
            .Returns(Task.CompletedTask);

        var handler = new ConfirmDonationCommandHandler(
            donationRepo.Object,
            campaignRepo.Object,
            context,
            uow.Object,
            TestClock.Create(),
            DefaultDonationOptions(),
            Mock.Of<ILogger<ConfirmDonationCommandHandler>>());

        var result = await handler.Handle(new ConfirmDonationCommand(donation.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        uow.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task FailDonation_WhenPending_MarksAsFailedWithReason()
    {
        var donation = Donation.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 75m, TestClock.FixedNowUtc);
        var donationRepo = new Mock<IGenericRepository<Donation>>();
        var uow = new Mock<IUnitOfWork>();
        donationRepo.Setup(r => r.GetByIdAsync(donation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(donation);

        var handler = new FailDonationCommandHandler(donationRepo.Object, uow.Object, TestClock.Create());
        var result = await handler.Handle(new FailDonationCommand(donation.Id, "Card declined"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(DonationStatus.Failed.ToString());
        result.Value.FailureReason.Should().Be("Card declined");
    }

    [Fact]
    public async Task GetMyDonations_ReturnsOnlyCurrentDonorsPaginatedDonations()
    {
        using var context = CreateInMemoryDbContext();
        var donorId = Guid.NewGuid();
        var otherDonorId = Guid.NewGuid();
        var campaignId = Guid.NewGuid();

        var campaign = CreateCampaign();
        context.Campaigns.Add(campaign);
        context.Donations.AddRange(
            Donation.Create(Guid.NewGuid(), campaign.Id, donorId, 50m, TestClock.FixedNowUtc),
            Donation.Create(Guid.NewGuid(), campaign.Id, donorId, 100m, TestClock.FixedNowUtc.AddMinutes(1)),
            Donation.Create(Guid.NewGuid(), campaign.Id, otherDonorId, 200m, TestClock.FixedNowUtc));
        await context.SaveChangesAsync();

        var handler = new GetMyDonationsQueryHandler(context);
        var result = await handler.Handle(new GetMyDonationsQuery(donorId, AcceptLanguage: "en", Page: 1, PageSize: 20), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalCount.Should().Be(2);
        result.Value.Items.Should().OnlyContain(d => d.DonorUserId == donorId && d.CampaignTitle == "Donation Campaign");
    }

    [Fact]
    public async Task GetDonationById_WhenOwnerOrAdmin_ReturnsDonationAndReturns404ForOtherUser()
    {
        using var context = CreateInMemoryDbContext();
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var campaign = CreateCampaign();
        var donation = Donation.Create(Guid.NewGuid(), campaign.Id, ownerId, 120m, TestClock.FixedNowUtc);

        context.Campaigns.Add(campaign);
        context.Donations.Add(donation);
        await context.SaveChangesAsync();

        var handler = new GetDonationByIdQueryHandler(context);

        var ownerResult = await handler.Handle(
            new GetDonationByIdQuery(donation.Id, ownerId, IsAdmin: false, AcceptLanguage: "ar"),
            CancellationToken.None);
        var adminResult = await handler.Handle(
            new GetDonationByIdQuery(donation.Id, otherUserId, IsAdmin: true, AcceptLanguage: "en"),
            CancellationToken.None);
        var unauthorizedResult = await handler.Handle(
            new GetDonationByIdQuery(donation.Id, otherUserId, IsAdmin: false, AcceptLanguage: "en"),
            CancellationToken.None);

        ownerResult.IsSuccess.Should().BeTrue();
        ownerResult.Value.CampaignTitle.Should().Be("حملة تبرع");
        adminResult.IsSuccess.Should().BeTrue();
        adminResult.Value.CampaignTitle.Should().Be("Donation Campaign");
        unauthorizedResult.IsFailure.Should().BeTrue();
        unauthorizedResult.Error.Code.Should().Be(DonationErrors.NotFound.Code);
    }

    [Fact]
    public async Task GetAdminDonations_AppliesStatusCampaignDonorAndDateRangeFilters()
    {
        using var context = CreateInMemoryDbContext();
        var campaignA = CreateCampaign();
        var campaignB = CreateCampaign();
        var donorA = Guid.NewGuid();
        var donorB = Guid.NewGuid();

        var d1 = Donation.Create(Guid.NewGuid(), campaignA.Id, donorA, 50m, TestClock.FixedNowUtc.AddDays(-2));
        d1.MarkAsSucceeded("DN-2026-000010", TestClock.FixedNowUtc.AddDays(-2));
        var d2 = Donation.Create(Guid.NewGuid(), campaignA.Id, donorA, 75m, TestClock.FixedNowUtc);
        var d3 = Donation.Create(Guid.NewGuid(), campaignB.Id, donorB, 90m, TestClock.FixedNowUtc);

        context.Campaigns.AddRange(campaignA, campaignB);
        context.Donations.AddRange(d1, d2, d3);
        await context.SaveChangesAsync();

        var handler = new GetAdminDonationsQueryHandler(context);
        var result = await handler.Handle(
            new GetAdminDonationsQuery(
                Page: 1,
                PageSize: 20,
                Status: DonationStatus.Succeeded,
                CampaignId: campaignA.Id,
                DonorId: donorA,
                From: TestClock.FixedNowUtc.AddDays(-3),
                To: TestClock.FixedNowUtc.AddDays(-1)),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalCount.Should().Be(1);
        result.Value.Items[0].Id.Should().Be(d1.Id);
    }

    [Fact]
    public async Task GetCampaignDonations_WhenUnauthorizedManager_ReturnsCampaignNotFound()
    {
        using var context = CreateInMemoryDbContext();
        var campaign = CreateCampaign();
        context.Campaigns.Add(campaign);
        await context.SaveChangesAsync();

        var authMock = new Mock<ICampaignAuthorizationService>();
        authMock.Setup(a => a.CanManageCampaignAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new GetCampaignDonationsQueryHandler(context, authMock.Object);
        var result = await handler.Handle(new GetCampaignDonationsQuery(campaign.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(CampaignErrors.NotFound.Code);
    }

    [Fact]
    public async Task ConfirmDonation_WithRealTrackedDbContext_ClearsChangeTrackerOnRollbackAndSucceedsOnRetry()
    {
        using var context = CreateInMemoryDbContext();
        var campaign = CreateCampaign(goalAmount: 1000m);
        var donation = Donation.Create(Guid.NewGuid(), campaign.Id, Guid.NewGuid(), 200m, TestClock.FixedNowUtc);

        context.Campaigns.Add(campaign);
        context.Donations.Add(donation);
        await context.SaveChangesAsync();

        using var realUnitOfWork = new FaultInjectingUnitOfWork(context, failFirstCommitWithConcurrency: true);
        var donationRepo = new GenericRepository<Donation>(context);
        var campaignRepo = new GenericRepository<Campaign>(context);

        var handler = new ConfirmDonationCommandHandler(
            donationRepo,
            campaignRepo,
            context,
            realUnitOfWork,
            TestClock.Create(),
            DefaultDonationOptions(),
            Mock.Of<ILogger<ConfirmDonationCommandHandler>>());

        var result = await handler.Handle(new ConfirmDonationCommand(donation.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(DonationStatus.Succeeded.ToString());
        result.Value.Amount.Should().Be(200m);

        var persistedCampaign = await context.Campaigns.AsNoTracking().SingleAsync(c => c.Id == campaign.Id);
        // Must count the 200m donation ONCE (200m), not double-counted (400m) and not failed with InvalidState!
        persistedCampaign.RaisedAmount.Should().Be(200m);
    }

    [Fact]
    public void DonationModel_ConfiguresUniqueIndexOnReceiptNumber()
    {
        using var context = CreateInMemoryDbContext();
        var entityType = context.Model.FindEntityType(typeof(Donation));

        entityType.Should().NotBeNull();
        var receiptIndex = entityType!
            .GetIndexes()
            .FirstOrDefault(i => i.Properties.Select(p => p.Name).SequenceEqual([nameof(Donation.ReceiptNumber)]));

        receiptIndex.Should().NotBeNull("ReceiptNumber requires a database unique index to guarantee uniqueness under concurrency (SRS §9.4)");
        receiptIndex!.IsUnique.Should().BeTrue();
    }

    private sealed class FaultInjectingUnitOfWork(AppDbContext context, bool failFirstCommitWithConcurrency)
        : IUnitOfWork
    {
        private readonly UnitOfWork _inner = new(context);
        private int _commitAttempts;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            _inner.SaveChangesAsync(cancellationToken);

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) =>
            _inner.BeginTransactionAsync(cancellationToken);

        public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            _commitAttempts++;
            if (failFirstCommitWithConcurrency && _commitAttempts == 1)
            {
                throw new DbUpdateConcurrencyException("Simulated concurrent RowVersion update before save.");
            }

            return _inner.CommitTransactionAsync(cancellationToken);
        }

        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) =>
            _inner.RollbackTransactionAsync(cancellationToken);

        public IGenericRepository<T> Repository<T>() where T : class =>
            _inner.Repository<T>();

        public void Dispose() => _inner.Dispose();
    }
}
