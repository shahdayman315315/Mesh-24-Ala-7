using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;

namespace Mesh247.Application.Features.Authentication.Commands.Register;

public sealed record RegisterCommand(
    string FullName,
    string Email,
    string Password,
    string ConfirmPassword) : IRequest<Result<RegisterResponseDto>>;
