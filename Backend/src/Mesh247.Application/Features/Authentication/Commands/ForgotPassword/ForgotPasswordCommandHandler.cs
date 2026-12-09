using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Dtos.Auth;
using Mesh247.Application.Interfaces.Services;
using Microsoft.Extensions.Options;

namespace Mesh247.Application.Features.Authentication.Commands.ForgotPassword;

public sealed class ForgotPasswordCommandHandler
    : IRequestHandler<ForgotPasswordCommand, Result<MessageResponseDto>>
{
    private const string GenericResponseMessage =
        "If an account with that email address exists, a password reset link has been sent.";

    private readonly IIdentityAuthService _identityAuthService;
    private readonly IEmailService _emailService;
    private readonly EmailSettings _emailSettings;

    public ForgotPasswordCommandHandler(
        IIdentityAuthService identityAuthService,
        IEmailService emailService,
        IOptions<EmailSettings> emailSettings)
    {
        _identityAuthService = identityAuthService;
        _emailService = emailService;
        _emailSettings = emailSettings.Value;
    }

    public async Task<Result<MessageResponseDto>> Handle(
        ForgotPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim();
        var user = await _identityAuthService.FindByEmailAsync(normalizedEmail, cancellationToken);

        if (user is not null && !string.IsNullOrWhiteSpace(user.Email))
        {
            var encodedToken = await _identityAuthService.GenerateEncodedPasswordResetTokenAsync(
                user,
                cancellationToken);

            var resetLink = BuildResetLink(user.Email, encodedToken);

            await _emailService.SendPasswordResetEmailAsync(
                user.Email,
                resetLink,
                cancellationToken);
        }

        return Result<MessageResponseDto>.Success(
            new MessageResponseDto(GenericResponseMessage),
            200);
    }

    private string BuildResetLink(string email, string encodedToken)
    {
        var baseUrl = _emailSettings.FrontendBaseUrl.TrimEnd('/');
        var route = _emailSettings.ResetPasswordRoute.StartsWith('/')
            ? _emailSettings.ResetPasswordRoute
            : "/" + _emailSettings.ResetPasswordRoute;

        var escapedEmail = Uri.EscapeDataString(email);
        var escapedToken = Uri.EscapeDataString(encodedToken);

        return $"{baseUrl}{route}?email={escapedEmail}&token={escapedToken}";
    }
}
