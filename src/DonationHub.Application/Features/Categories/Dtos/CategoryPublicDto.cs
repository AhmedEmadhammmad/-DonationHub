namespace DonationHub.Application.Features.Categories.Dtos;

/// <summary>
/// Public localized category view returning Name and Description in the requested culture (CMP-11).
/// </summary>
public sealed class CategoryPublicDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}
