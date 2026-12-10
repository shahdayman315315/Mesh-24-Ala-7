import 'package:dio/dio.dart';

import '../../../../core/api/api_consumer.dart';
import '../../../../core/storage/token_storage.dart';
import '../../../../core/utils/jwt_payload_parser.dart';
import '../models/auth_dtos.dart';
import '../models/user_model.dart';
import 'auth_remote_datasource.dart';

/// Real backend authentication datasource for register, login, refresh, and logout.
class AuthRealDataSource implements AuthRemoteDataSource {
  const AuthRealDataSource(this._apiConsumer, this._tokenStorage);

  final ApiConsumer _apiConsumer;
  final TokenStorage _tokenStorage;

  @override
  Future<UserModel> signIn({
    required String email,
    required String password,
  }) async {
    final request = LoginRequestDto(email: email, password: password);
    final data = await _apiConsumer.post(
      '/api/auth/login',
      data: request.toJson(),
    );
    final tokens = AuthTokensDto.fromJson(data as Map<String, dynamic>);
    await _saveTokens(tokens);

    return tokens.toUserModel(fallbackEmail: email);
  }

  @override
  Future<UserModel> createAccount({
    required String fullName,
    required String email,
    required String password,
    String? confirmPassword,
  }) async {
    final registerRequest = RegisterRequestDto(
      fullName: fullName,
      email: email,
      password: password,
      confirmPassword: confirmPassword ?? password,
    );
    final registerData = await _apiConsumer.post(
      '/api/auth/register',
      data: registerRequest.toJson(),
    );
    final registered = RegisterResponseDto.fromJson(
      registerData as Map<String, dynamic>,
    );

    // Register returns 201 without tokens; auto-login to obtain session tokens.
    final loginRequest = LoginRequestDto(email: email, password: password);
    final loginData = await _apiConsumer.post(
      '/api/auth/login',
      data: loginRequest.toJson(),
    );
    final tokens = AuthTokensDto.fromJson(loginData as Map<String, dynamic>);
    await _saveTokens(tokens);

    return tokens.toUserModel(
      fallbackUserId: registered.userId,
      fallbackFullName: registered.fullName.isNotEmpty
          ? registered.fullName
          : fullName,
      fallbackEmail: registered.email.isNotEmpty ? registered.email : email,
      hasCompletedWorkProfile: false,
    );
  }

  @override
  Future<void> forgotPassword({required String email}) async {
    final request = ForgotPasswordRequestDto(email: email);
    await _apiConsumer.post(
      '/api/auth/forgot-password',
      data: request.toJson(),
    );
  }

  @override
  Future<void> verifyResetOtp({
    required String email,
    required String otp,
  }) async {
    final request = VerifyResetOtpRequestDto(email: email, otp: otp);
    await _apiConsumer.post(
      '/api/auth/verify-reset-otp',
      data: request.toJson(),
    );
  }

  @override
  Future<void> resetPassword({
    required String email,
    required String otp,
    required String newPassword,
    required String confirmNewPassword,
  }) async {
    final request = ResetPasswordRequestDto(
      email: email,
      otp: otp,
      newPassword: newPassword,
      confirmNewPassword: confirmNewPassword,
    );
    await _apiConsumer.post(
      '/api/auth/reset-password',
      data: request.toJson(),
    );
  }

  @override
  Future<void> signOut() async {
    try {
      final refreshToken = await _tokenStorage.getRefreshToken();
      if (refreshToken != null && refreshToken.isNotEmpty) {
        await _apiConsumer.post(
          '/api/auth/logout',
          data: LogoutRequestDto(refreshToken: refreshToken).toJson(),
        );
      }
    } catch (_) {
      // Always clear local tokens even if the remote logout call fails.
    } finally {
      await _tokenStorage.clear();
    }
  }

  @override
  Future<UserModel?> getCurrentUser() async {
    final tokens = await _tokenStorage.getTokens();
    if (tokens == null) return null;

    if (tokens.isRefreshTokenExpired) {
      await _tokenStorage.clear();
      return null;
    }

    if (tokens.isAccessTokenExpired) {
      try {
        final data = await _apiConsumer.post(
          '/api/auth/refresh',
          data: RefreshRequestDto(refreshToken: tokens.refreshToken).toJson(),
        );
        final refreshed = AuthTokensDto.fromJson(data as Map<String, dynamic>);
        if (refreshed.accessToken.isEmpty || refreshed.refreshToken.isEmpty) {
          await _tokenStorage.clear();
          return null;
        }
        await _saveTokens(refreshed);
        return refreshed.toUserModel();
      } on DioException {
        await _tokenStorage.clear();
        return null;
      } catch (_) {
        await _tokenStorage.clear();
        return null;
      }
    }

    final claims = JwtPayloadParser.parse(tokens.accessToken);
    return UserModel(
      id: claims.userId,
      fullName: claims.name,
      email: claims.email,
      hasCompletedWorkProfile: false,
    );
  }

  Future<void> _saveTokens(AuthTokensDto tokens) {
    return _tokenStorage.saveTokens(
      accessToken: tokens.accessToken,
      accessTokenExpiresAtUtc: tokens.accessTokenExpiresAtUtc,
      refreshToken: tokens.refreshToken,
      refreshTokenExpiresAtUtc: tokens.refreshTokenExpiresAtUtc,
    );
  }
}
