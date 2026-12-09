using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;

namespace Mesh247.Application.Features.Authentication.Commands.Login;

public sealed record LoginCommand(
    string Email,
    string Password) : IRequest<Result<AuthTokensResponseDto>>;
