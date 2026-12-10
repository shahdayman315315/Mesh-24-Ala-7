import 'package:dio/dio.dart';

import '../../../../core/api/api_consumer.dart';
import '../models/profile_dtos.dart';
import '../models/work_profile_model.dart';
import 'profile_remote_datasource.dart';

/// Real backend profile datasource for `/api/profile/me`, `/api/work-profile`,
/// and `/api/work-profile/me`.
class ProfileRealDataSource implements ProfileRemoteDataSource {
  const ProfileRealDataSource(this._apiConsumer);

  final ApiConsumer _apiConsumer;

  @override
  Future<UserProfileModel?> getMyProfile() async {
    try {
      final data = await _apiConsumer.get('/api/profile/me');
      if (data == null) return null;
      return UserProfileModel.fromJson(data as Map<String, dynamic>);
    } on DioException catch (e) {
      if (e.response?.statusCode == 404) {
        return null;
      }
      rethrow;
    }
  }

  @override
  Future<WorkProfileModel?> getWorkProfile() async {
    try {
      final data = await _apiConsumer.get('/api/work-profile/me');
      if (data == null) return null;
      return WorkProfileModel.fromJson(data as Map<String, dynamic>);
    } on DioException catch (e) {
      if (e.response?.statusCode == 404) {
        return null;
      }
      rethrow;
    }
  }

  @override
  Future<WorkProfileModel> saveWorkProfile(WorkProfileModel profile) async {
    final payload = WorkProfileRequestDto.fromEntity(profile).toJson();
    try {
      final data = await _apiConsumer.post(
        '/api/work-profile',
        data: payload,
      );
      return WorkProfileModel.fromJson(data as Map<String, dynamic>);
    } on DioException catch (e) {
      if (e.response?.statusCode == 409) {
        final data = await _apiConsumer.put(
          '/api/work-profile/me',
          data: payload,
        );
        return WorkProfileModel.fromJson(data as Map<String, dynamic>);
      }
      rethrow;
    }
  }

  @override
  Future<WorkProfileModel> updateWorkProfile(WorkProfileModel profile) async {
    final payload = WorkProfileRequestDto.fromEntity(profile).toJson();
    final data = await _apiConsumer.put(
      '/api/work-profile/me',
      data: payload,
    );
    return WorkProfileModel.fromJson(data as Map<String, dynamic>);
  }
}
