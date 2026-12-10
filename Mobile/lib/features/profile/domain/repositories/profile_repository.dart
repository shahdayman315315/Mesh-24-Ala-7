import '../../../../core/api/api_result.dart';
import '../entities/user_profile_entity.dart';
import '../entities/work_profile_entity.dart';

abstract class ProfileRepository {
  Future<ApiResult<UserProfileEntity?>> getMyProfile();

  Future<ApiResult<WorkProfileEntity?>> getWorkProfile();

  Future<ApiResult<WorkProfileEntity>> saveWorkProfile(
    WorkProfileEntity profile,
  );

  Future<ApiResult<WorkProfileEntity>> updateWorkProfile(
    WorkProfileEntity profile,
  );
}
