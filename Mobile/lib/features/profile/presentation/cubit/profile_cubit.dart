import 'package:flutter_bloc/flutter_bloc.dart';

import '../../../../core/error/error_copy.dart';
import '../../../../core/error/failures.dart';
import '../../domain/entities/user_profile_entity.dart';
import '../../domain/entities/work_profile_entity.dart';
import '../../domain/usecases/profile_usecases.dart';
import 'profile_state.dart';

class ProfileCubit extends Cubit<ProfileState> {
  ProfileCubit({
    required this._getMyProfileUseCase,
    required this._saveWorkProfileUseCase,
    required this._updateWorkProfileUseCase,
  }) : super(const ProfileInitial());

  final GetMyProfileUseCase _getMyProfileUseCase;
  final SaveWorkProfileUseCase _saveWorkProfileUseCase;
  final UpdateWorkProfileUseCase _updateWorkProfileUseCase;

  UserProfileEntity? _cachedUserProfile;
  bool _hasLoaded = false;

  UserProfileEntity? get cachedUserProfile => _cachedUserProfile;

  Future<void> loadProfile({bool forceRefresh = false}) async {
    if (!forceRefresh && _hasLoaded) {
      return;
    }

    emit(const ProfileLoading());
    final result = await _getMyProfileUseCase();
    result.fold(
      onSuccess: (userProfile) {
        _cachedUserProfile = userProfile;
        _hasLoaded = true;
        final workProfile = userProfile?.workProfile;
        if (workProfile == null) {
          emit(ProfileEmpty(userProfile: userProfile));
        } else {
          emit(ProfileSuccess(workProfile, userProfile: userProfile));
        }
      },
      onFailure: _emitFailure,
    );
  }

  Future<void> saveProfile(WorkProfileEntity profile) async {
    emit(const ProfileLoading());
    final result = await _saveWorkProfileUseCase(profile);
    await result.fold(
      onSuccess: (saved) async {
        await _refreshAfterMutation(saved);
      },
      onFailure: (failure) async => _emitFailure(failure),
    );
  }

  Future<void> updateProfile(WorkProfileEntity profile) async {
    emit(const ProfileLoading());
    final result = await _updateWorkProfileUseCase(profile);
    await result.fold(
      onSuccess: (updated) async {
        await _refreshAfterMutation(updated);
      },
      onFailure: (failure) async => _emitFailure(failure),
    );
  }

  Future<void> _refreshAfterMutation(WorkProfileEntity savedWorkProfile) async {
    final profileResult = await _getMyProfileUseCase();
    profileResult.fold(
      onSuccess: (refreshed) {
        _cachedUserProfile =
            refreshed ??
            _cachedUserProfile?.copyWith(workProfile: savedWorkProfile);
        _hasLoaded = true;
        emit(
          ProfileSuccess(
            _cachedUserProfile?.workProfile ?? savedWorkProfile,
            userProfile: _cachedUserProfile,
          ),
        );
      },
      onFailure: (_) {
        _cachedUserProfile = _cachedUserProfile?.copyWith(
          workProfile: savedWorkProfile,
        );
        _hasLoaded = true;
        emit(
          ProfileSuccess(savedWorkProfile, userProfile: _cachedUserProfile),
        );
      },
    );
  }

  void _emitFailure(Failure failure) {
    emit(
      ProfileError(
        failure.message,
        errorType: AppErrorType.fromFailure(failure),
        fieldErrors: failure is ValidationFailure
            ? failure.fieldErrors
            : const {},
        detail: failure is ValidationFailure ? failure.detail : null,
      ),
    );
  }

  void reset() {
    _cachedUserProfile = null;
    _hasLoaded = false;
    emit(const ProfileInitial());
  }
}
