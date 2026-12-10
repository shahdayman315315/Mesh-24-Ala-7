namespace Mesh247.Application.Dtos.Auth;

public sealed record RegisterRequestDto(
    string FullName,
    string Email,
    string Password,
    string ConfirmPassword);

public sealed record RegisterResponseDto(
    string UserId,
    string FullName,
    string Email,
    DateTime CreatedAtUtc);

public sealed record LoginRequestDto(
    string Email,
    string Password);

public sealed record RefreshTokenRequestDto(
    string RefreshToken);

public sealed record LogoutRequestDto(
    string RefreshToken);

public sealed record AuthTokensResponseDto(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    string TokenType = "Bearer");

public sealed record ForgotPasswordRequestDto(
    string Email);

public sealed record VerifyResetOtpRequestDto(
    string Email,
    string Otp);

public sealed record ResetPasswordRequestDto(
    string Email,
    string Otp,
    string NewPassword,
    string ConfirmNewPassword);

public sealed record MessageResponseDto(
    string Message);
