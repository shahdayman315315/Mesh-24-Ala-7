using System.Text;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Mesh247.Infrastructure.Identity;

public sealed class IdentityAuthService : IIdentityAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public IdentityAuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return _userManager.FindByEmailAsync(email);
    }

    public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return _userManager.FindByIdAsync(userId);
    }

    public async Task<IdentityCreateResult> CreateUserAsync(
        ApplicationUser user,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var identityResult = await _userManager.CreateAsync(user, password);
        if (identityResult.Succeeded)
        {
            return new IdentityCreateResult(true, new Dictionary<string, string[]>());
        }

        var errors = identityResult.Errors
            .GroupBy(e => MapIdentityErrorField(e.Code))
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.Description).Distinct().ToArray());

        return new IdentityCreateResult(false, errors);
    }

    public async Task<PasswordVerificationStatus> CheckPasswordSignInAsync(
        ApplicationUser user,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        if (signInResult.Succeeded)
        {
            return PasswordVerificationStatus.Succeeded;
        }

        if (signInResult.IsLockedOut)
        {
            return PasswordVerificationStatus.LockedOut;
        }

        return PasswordVerificationStatus.InvalidCredentials;
    }

    public async Task<string> GenerateEncodedPasswordResetTokenAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var rawToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));
    }

    public async Task<IdentityPasswordResetResult> ResetPasswordAsync(
        ApplicationUser user,
        string encodedToken,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string decodedToken;
        try
        {
            var tokenBytes = WebEncoders.Base64UrlDecode(encodedToken);
            decodedToken = Encoding.UTF8.GetString(tokenBytes);
        }
        catch (FormatException)
        {
            return new IdentityPasswordResetResult(false, true, new Dictionary<string, string[]>());
        }

        var identityResult = await _userManager.ResetPasswordAsync(user, decodedToken, newPassword);
        if (identityResult.Succeeded)
        {
            return new IdentityPasswordResetResult(true, false, new Dictionary<string, string[]>());
        }

        var passwordErrors = identityResult.Errors
            .Where(e => e.Code.Contains("Password", StringComparison.OrdinalIgnoreCase))
            .Select(e => e.Description)
            .Distinct()
            .ToArray();

        if (passwordErrors.Length > 0)
        {
            return new IdentityPasswordResetResult(
                false,
                false,
                new Dictionary<string, string[]> { ["NewPassword"] = passwordErrors });
        }

        return new IdentityPasswordResetResult(false, true, new Dictionary<string, string[]>());
    }

    private static string MapIdentityErrorField(string errorCode)
    {
        if (errorCode.Contains("Password", StringComparison.OrdinalIgnoreCase))
        {
            return "Password";
        }

        if (errorCode.Contains("Email", StringComparison.OrdinalIgnoreCase) ||
            errorCode.Contains("UserName", StringComparison.OrdinalIgnoreCase))
        {
            return "Email";
        }

        return "Registration";
    }
}
