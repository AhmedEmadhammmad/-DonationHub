using DonationHub.Application.Features.Categories.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;

namespace DonationHub.Application.Features.Categories.GetCategoryById;

/// <summary>
/// Query retrieving a single category localized for public access (CAT-03, CMP-11).
/// </summary>
public sealed record GetCategoryByIdQuery(Guid Id) : IRequest<Result<CategoryPublicDto>>;
