import '../../../../core/api/api_result.dart';
import '../../../../core/error/error_handler.dart';
import '../../domain/entities/user_profile_entity.dart';
import '../../domain/entities/work_profile_entity.dart';
import '../../domain/repositories/profile_repository.dart';
import '../datasources/profile_remote_datasource.dart';
import '../models/work_profile_model.dart';

class ProfileRepositoryImpl implements ProfileRepository {
  const ProfileRepositoryImpl(this._remoteDataSource);

  final ProfileRemoteDataSource _remoteDataSource;

  @override
  Future<ApiResult<UserProfileEntity?>> getMyProfile() async {
    try {
      final profile = await _remoteDataSource.getMyProfile();
      return ApiResult.success(profile);
    } catch (e) {
      return ApiResult.failure(ErrorHandler.handle(e));
    }
  }

  @override
  Future<ApiResult<WorkProfileEntity?>> getWorkProfile() async {
    try {
      final profile = await _remoteDataSource.getWorkProfile();
      return ApiResult.success(profile);
    } catch (e) {
      return ApiResult.failure(ErrorHandler.handle(e));
    }
  }

  @override
  Future<ApiResult<WorkProfileEntity>> saveWorkProfile(
    WorkProfileEntity profile,
  ) async {
    try {
      final saved = await _remoteDataSource.saveWorkProfile(
        WorkProfileModel.fromEntity(profile),
      );
      return ApiResult.success(saved);
    } catch (e) {
      return ApiResult.failure(ErrorHandler.handle(e));
    }
  }

  @override
  Future<ApiResult<WorkProfileEntity>> updateWorkProfile(
    WorkProfileEntity profile,
  ) async {
    try {
      final updated = await _remoteDataSource.updateWorkProfile(
        WorkProfileModel.fromEntity(profile),
      );
      return ApiResult.success(updated);
    } catch (e) {
      return ApiResult.failure(ErrorHandler.handle(e));
    }
  }
}
