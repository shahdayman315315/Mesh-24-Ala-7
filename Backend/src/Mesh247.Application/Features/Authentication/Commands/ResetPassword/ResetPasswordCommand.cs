using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;

namespace Mesh247.Application.Features.Authentication.Commands.ResetPassword;

public sealed record ResetPasswordCommand(
    string Email,
    string Token,
    string NewPassword,
    string ConfirmNewPassword) : IRequest<Result<MessageResponseDto>>;
