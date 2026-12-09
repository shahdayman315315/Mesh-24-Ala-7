using Mesh247.Domain.Entities;

namespace Mesh247.Application.Interfaces.Services;

public sealed record IdentityCreateResult(
    bool Succeeded,
    IDictionary<string, string[]> Errors);

public enum PasswordVerificationStatus
{
    Succeeded,
    InvalidCredentials,
    LockedOut
}

public sealed record IdentityPasswordResetResult(
    bool Succeeded,
    bool IsInvalidOrExpiredToken,
    IDictionary<string, string[]> Errors);

public interface IIdentityAuthService
{
    Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<IdentityCreateResult> CreateUserAsync(
        ApplicationUser user,
        string password,
        CancellationToken cancellationToken = default);

    Task<PasswordVerificationStatus> CheckPasswordSignInAsync(
        ApplicationUser user,
        string password,
        CancellationToken cancellationToken = default);

    Task<string> GenerateEncodedPasswordResetTokenAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default);

    Task<IdentityPasswordResetResult> ResetPasswordAsync(
        ApplicationUser user,
        string encodedToken,
        string newPassword,
        CancellationToken cancellationToken = default);
}
