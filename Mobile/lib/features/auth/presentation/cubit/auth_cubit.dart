import 'package:flutter_bloc/flutter_bloc.dart';

import '../../../../core/error/failures.dart';
import '../../domain/usecases/auth_usecases.dart';
import 'auth_state.dart';

class AuthCubit extends Cubit<AuthState> {
  AuthCubit({
    required this._signInUseCase,
    required this._createAccountUseCase,
    required this._forgotPasswordUseCase,
    required this._verifyResetOtpUseCase,
    required this._resetPasswordUseCase,
    required this._signOutUseCase,
    required this._getCurrentUserUseCase,
  }) : super(const AuthInitial());

  final SignInUseCase _signInUseCase;
  final CreateAccountUseCase _createAccountUseCase;
  final ForgotPasswordUseCase _forgotPasswordUseCase;
  final VerifyResetOtpUseCase _verifyResetOtpUseCase;
  final ResetPasswordUseCase _resetPasswordUseCase;
  final SignOutUseCase _signOutUseCase;
  final GetCurrentUserUseCase _getCurrentUserUseCase;

  bool _hasSeenOnboarding = false;
  String? _resetEmail;
  String? _resetOtp;

  bool get hasSeenOnboarding => _hasSeenOnboarding;
  String? get resetEmail => _resetEmail;

  void clearPasswordResetFlow() {
    _resetEmail = null;
    _resetOtp = null;
  }

  void clearResetOtp() {
    _resetOtp = null;
  }

  void markOnboardingSeen() {
    _hasSeenOnboarding = true;
  }

  Future<void> resolveSplash() async {
    await Future<void>.delayed(const Duration(milliseconds: 1400));
    if (isClosed) return;

    final result = await _getCurrentUserUseCase();
    if (isClosed) return;

    result.fold(
      onSuccess: (user) {
        if (user != null) {
          emit(AuthSuccess(user: user));
        } else if (!_hasSeenOnboarding) {
          emit(const AuthEmpty(shouldShowOnboarding: true));
        } else {
          emit(const AuthEmpty());
        }
      },
      onFailure: (_) {
        if (!_hasSeenOnboarding) {
          emit(const AuthEmpty(shouldShowOnboarding: true));
        } else {
          emit(const AuthEmpty());
        }
      },
    );
  }

  Future<void> checkSession() async {
    emit(const AuthLoading());
    final result = await _getCurrentUserUseCase();
    result.fold(
      onSuccess: (user) {
        if (user == null) {
          emit(const AuthEmpty());
        } else {
          emit(AuthSuccess(user: user));
        }
      },
      onFailure: _emitFailure,
    );
  }

  Future<void> signIn({required String email, required String password}) async {
    emit(const AuthLoading());
    final result = await _signInUseCase(email: email, password: password);
    result.fold(
      onSuccess: (user) => emit(AuthSuccess(user: user)),
      onFailure: _emitFailure,
    );
  }

  Future<void> createAccount({
    required String fullName,
    required String email,
    required String password,
    String? confirmPassword,
  }) async {
    emit(const AuthLoading());
    final result = await _createAccountUseCase(
      fullName: fullName,
      email: email,
      password: password,
      confirmPassword: confirmPassword,
    );
    result.fold(
      onSuccess: (user) => emit(AuthSuccess(user: user)),
      onFailure: _emitFailure,
    );
  }

  Future<void> forgotPassword({
    required String email,
    bool isResend = false,
  }) async {
    final trimmedEmail = email.trim();
    emit(const AuthLoading());
    final result = await _forgotPasswordUseCase(email: trimmedEmail);
    result.fold(
      onSuccess: (_) {
        _resetEmail = trimmedEmail;
        _resetOtp = null;
        emit(ForgotPasswordCodeSent(email: trimmedEmail, isResend: isResend));
      },
      onFailure: _emitFailure,
    );
  }

  Future<void> verifyResetOtp({required String otp}) async {
    final email = _resetEmail;
    if (email == null || email.isEmpty) {
      emit(const AuthError('Please enter your email and request a new code.'));
      return;
    }

    final trimmedOtp = otp.trim();
    emit(const AuthLoading());
    final result = await _verifyResetOtpUseCase(email: email, otp: trimmedOtp);
    result.fold(
      onSuccess: (_) {
        _resetOtp = trimmedOtp;
        emit(const ResetOtpVerified());
      },
      onFailure: _emitFailure,
    );
  }

  Future<void> resetPassword({
    required String newPassword,
    required String confirmNewPassword,
  }) async {
    final email = _resetEmail;
    final otp = _resetOtp;
    if (email == null || email.isEmpty || otp == null || otp.isEmpty) {
      emit(const AuthError('Your verification session expired. Please start again.'));
      return;
    }

    emit(const AuthLoading());
    final result = await _resetPasswordUseCase(
      email: email,
      otp: otp,
      newPassword: newPassword,
      confirmNewPassword: confirmNewPassword,
    );
    result.fold(
      onSuccess: (_) {
        clearPasswordResetFlow();
        emit(const PasswordResetSuccess());
      },
      onFailure: _emitFailure,
    );
  }

  Future<void> signOut() async {
    emit(const AuthLoading());
    await _signOutUseCase();
    if (!isClosed) {
      emit(const AuthEmpty());
    }
  }

  void _emitFailure(Failure failure) {
    emit(
      AuthError(
        failure.message,
        fieldErrors: failure is ValidationFailure
            ? failure.fieldErrors
            : const {},
        detail: failure is ValidationFailure ? failure.detail : null,
        isEmailAlreadyRegistered: failure is EmailAlreadyRegisteredFailure,
      ),
    );
  }
}
