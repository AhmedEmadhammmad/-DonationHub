namespace DonationHub.Application.Features.Donations.Dtos;

public sealed record DonationDto
{
    public Guid Id { get; init; }
    public Guid CampaignId { get; init; }
    public string? CampaignTitle { get; init; }
    public Guid DonorUserId { get; init; }
    public decimal Amount { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public string? ReceiptNumber { get; init; }
    public string? FailureReason { get; init; }
}
