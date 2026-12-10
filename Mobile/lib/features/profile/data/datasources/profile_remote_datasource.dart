import '../models/profile_dtos.dart';
import '../models/work_profile_model.dart';

abstract class ProfileRemoteDataSource {
  Future<UserProfileModel?> getMyProfile();

  Future<WorkProfileModel?> getWorkProfile();

  Future<WorkProfileModel> saveWorkProfile(WorkProfileModel profile);

  Future<WorkProfileModel> updateWorkProfile(WorkProfileModel profile);
}
