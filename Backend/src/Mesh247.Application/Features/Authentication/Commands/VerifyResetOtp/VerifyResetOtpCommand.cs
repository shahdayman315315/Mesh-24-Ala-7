using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;

namespace Mesh247.Application.Features.Authentication.Commands.VerifyResetOtp;

public sealed record VerifyResetOtpCommand(
    string Email,
    string Otp) : IRequest<Result<MessageResponseDto>>;
