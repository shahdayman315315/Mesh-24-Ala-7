import '../../../../core/api/api_result.dart';
import '../entities/user_entity.dart';

abstract class AuthRepository {
  Future<ApiResult<UserEntity>> signIn({
    required String email,
    required String password,
  });

  Future<ApiResult<UserEntity>> createAccount({
    required String fullName,
    required String email,
    required String password,
    String? confirmPassword,
  });

  Future<ApiResult<void>> forgotPassword({required String email});

  Future<ApiResult<void>> verifyResetOtp({
    required String email,
    required String otp,
  });

  Future<ApiResult<void>> resetPassword({
    required String email,
    required String otp,
    required String newPassword,
    required String confirmNewPassword,
  });

  Future<ApiResult<void>> signOut();

  Future<ApiResult<UserEntity?>> getCurrentUser();
}
