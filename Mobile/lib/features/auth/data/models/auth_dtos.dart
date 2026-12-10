import '../../../../core/utils/jwt_payload_parser.dart';
import 'user_model.dart';

/// Request DTO for `POST /api/auth/register`.
class RegisterRequestDto {
  const RegisterRequestDto({
    required this.fullName,
    required this.email,
    required this.password,
    required this.confirmPassword,
  });

  final String fullName;
  final String email;
  final String password;
  final String confirmPassword;

  Map<String, dynamic> toJson() {
    return {
      'fullName': fullName,
      'email': email,
      'password': password,
      'confirmPassword': confirmPassword,
    };
  }
}

/// Response DTO for `POST /api/auth/register` (201 Created, no tokens).
class RegisterResponseDto {
  const RegisterResponseDto({
    required this.userId,
    required this.fullName,
    required this.email,
    required this.createdAtUtc,
  });

  final String userId;
  final String fullName;
  final String email;
  final DateTime? createdAtUtc;

  factory RegisterResponseDto.fromJson(Map<String, dynamic> json) {
    return RegisterResponseDto(
      userId: json['userId']?.toString() ?? '',
      fullName: json['fullName'] as String? ?? '',
      email: json['email'] as String? ?? '',
      createdAtUtc: _parseUtc(json['createdAtUtc']),
    );
  }
}

/// Request DTO for `POST /api/auth/login`.
class LoginRequestDto {
  const LoginRequestDto({required this.email, required this.password});

  final String email;
  final String password;

  Map<String, dynamic> toJson() => {'email': email, 'password': password};
}

/// Request DTO for `POST /api/auth/refresh`.
class RefreshRequestDto {
  const RefreshRequestDto({required this.refreshToken});

  final String refreshToken;

  Map<String, dynamic> toJson() => {'refreshToken': refreshToken};
}

/// Request DTO for `POST /api/auth/logout`.
class LogoutRequestDto {
  const LogoutRequestDto({required this.refreshToken});

  final String refreshToken;

  Map<String, dynamic> toJson() => {'refreshToken': refreshToken};
}

/// Request DTO for `POST /api/auth/forgot-password`.
class ForgotPasswordRequestDto {
  const ForgotPasswordRequestDto({required this.email});

  final String email;

  Map<String, dynamic> toJson() => {'email': email};
}

/// Request DTO for `POST /api/auth/verify-reset-otp`.
class VerifyResetOtpRequestDto {
  const VerifyResetOtpRequestDto({required this.email, required this.otp});

  final String email;
  final String otp;

  Map<String, dynamic> toJson() => {'email': email, 'otp': otp};
}

/// Request DTO for `POST /api/auth/reset-password`.
class ResetPasswordRequestDto {
  const ResetPasswordRequestDto({
    required this.email,
    required this.otp,
    required this.newPassword,
    required this.confirmNewPassword,
  });

  final String email;
  final String otp;
  final String newPassword;
  final String confirmNewPassword;

  Map<String, dynamic> toJson() => {
    'email': email,
    'otp': otp,
    'newPassword': newPassword,
    'confirmNewPassword': confirmNewPassword,
  };
}

/// Response DTO for `POST /api/auth/login` and `POST /api/auth/refresh`.
class AuthTokensDto {
  const AuthTokensDto({
    required this.accessToken,
    required this.accessTokenExpiresAtUtc,
    required this.refreshToken,
    required this.refreshTokenExpiresAtUtc,
    required this.tokenType,
  });

  final String accessToken;
  final DateTime accessTokenExpiresAtUtc;
  final String refreshToken;
  final DateTime refreshTokenExpiresAtUtc;
  final String tokenType;

  factory AuthTokensDto.fromJson(Map<String, dynamic> json) {
    final now = DateTime.now().toUtc();
    return AuthTokensDto(
      accessToken: json['accessToken'] as String? ?? '',
      accessTokenExpiresAtUtc:
          _parseUtc(json['accessTokenExpiresAtUtc']) ??
          now.add(const Duration(minutes: 15)),
      refreshToken: json['refreshToken'] as String? ?? '',
      refreshTokenExpiresAtUtc:
          _parseUtc(json['refreshTokenExpiresAtUtc']) ??
          now.add(const Duration(days: 7)),
      tokenType: json['tokenType'] as String? ?? 'Bearer',
    );
  }

  /// Maps the JWT payload (`name`, `email`, `sub`) to [UserModel], falling
  /// back gracefully to the provided values if JWT parsing fails.
  UserModel toUserModel({
    String? fallbackUserId,
    String? fallbackFullName,
    String? fallbackEmail,
    bool hasCompletedWorkProfile = false,
  }) {
    final claims = JwtPayloadParser.parse(accessToken);
    return UserModel(
      id: claims.userId.isNotEmpty ? claims.userId : (fallbackUserId ?? ''),
      fullName: claims.name.isNotEmpty
          ? claims.name
          : (fallbackFullName ?? ''),
      email: claims.email.isNotEmpty ? claims.email : (fallbackEmail ?? ''),
      hasCompletedWorkProfile: hasCompletedWorkProfile,
    );
  }
}

DateTime? _parseUtc(dynamic raw) {
  if (raw is! String || raw.trim().isEmpty) return null;
  return DateTime.tryParse(raw.trim())?.toUtc();
}
