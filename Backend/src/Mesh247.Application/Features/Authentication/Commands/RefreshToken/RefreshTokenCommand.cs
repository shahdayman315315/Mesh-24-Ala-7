using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;

namespace Mesh247.Application.Features.Authentication.Commands.RefreshToken;

public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<Result<AuthTokensResponseDto>>;
