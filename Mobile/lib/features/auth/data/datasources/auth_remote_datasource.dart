import '../models/user_model.dart';

abstract class AuthRemoteDataSource {
  Future<UserModel> signIn({required String email, required String password});

  Future<UserModel> createAccount({
    required String fullName,
    required String email,
    required String password,
    String? confirmPassword,
  });

  Future<void> forgotPassword({required String email});

  Future<void> verifyResetOtp({required String email, required String otp});

  Future<void> resetPassword({
    required String email,
    required String otp,
    required String newPassword,
    required String confirmNewPassword,
  });

  Future<void> signOut();

  Future<UserModel?> getCurrentUser();
}
