using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Profile;

namespace Mesh247.Application.Features.Profile.Queries.GetMyProfile;

public sealed record GetMyProfileQuery(string UserId) : IRequest<Result<UserProfileResponseDto>>;
