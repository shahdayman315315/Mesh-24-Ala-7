import '../../../../core/api/api_result.dart';
import '../entities/user_profile_entity.dart';
import '../entities/work_profile_entity.dart';
import '../repositories/profile_repository.dart';

class GetMyProfileUseCase {
  const GetMyProfileUseCase(this._repository);

  final ProfileRepository _repository;

  Future<ApiResult<UserProfileEntity?>> call() {
    return _repository.getMyProfile();
  }
}

class GetWorkProfileUseCase {
  const GetWorkProfileUseCase(this._repository);

  final ProfileRepository _repository;

  Future<ApiResult<WorkProfileEntity?>> call() {
    return _repository.getWorkProfile();
  }
}

class SaveWorkProfileUseCase {
  const SaveWorkProfileUseCase(this._repository);

  final ProfileRepository _repository;

  Future<ApiResult<WorkProfileEntity>> call(WorkProfileEntity profile) {
    return _repository.saveWorkProfile(profile);
  }
}

class UpdateWorkProfileUseCase {
  const UpdateWorkProfileUseCase(this._repository);

  final ProfileRepository _repository;

  Future<ApiResult<WorkProfileEntity>> call(WorkProfileEntity profile) {
    return _repository.updateWorkProfile(profile);
  }
}
