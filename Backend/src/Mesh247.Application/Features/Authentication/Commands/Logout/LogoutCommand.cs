using MediatR;
using Mesh247.Application.Common.Models;

namespace Mesh247.Application.Features.Authentication.Commands.Logout;

public sealed record LogoutCommand(
    string UserId,
    string RefreshToken) : IRequest<Result>;
