using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;

namespace Mesh247.Application.Features.Authentication.Commands.Register;

public sealed class RegisterCommandHandler : IRequestHandler<RegisterCommand, Result<RegisterResponseDto>>
{
    private readonly IIdentityAuthService _identityAuthService;

    public RegisterCommandHandler(IIdentityAuthService identityAuthService)
    {
        _identityAuthService = identityAuthService;
    }

    public async Task<Result<RegisterResponseDto>> Handle(
        RegisterCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim();

        var existingUser = await _identityAuthService.FindByEmailAsync(normalizedEmail, cancellationToken);
        if (existingUser is not null)
        {
            return Result<RegisterResponseDto>.Failure(
                "Email already registered",
                "An account with this email address already exists.",
                409);
        }

        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            UserName = normalizedEmail,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await _identityAuthService.CreateUserAsync(
            user,
            request.Password,
            cancellationToken);

        if (!createResult.Succeeded)
        {
            return Result<RegisterResponseDto>.ValidationFailure(createResult.Errors);
        }

        var response = new RegisterResponseDto(
            user.Id,
            user.FullName,
            user.Email,
            user.CreatedAtUtc);

        return Result<RegisterResponseDto>.Success(response, 201);
    }
}
