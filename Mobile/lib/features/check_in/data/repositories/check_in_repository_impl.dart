import '../../../../core/api/api_result.dart';
import '../../../../core/error/error_handler.dart';
import '../../domain/entities/check_in_entity.dart';
import '../../domain/entities/dashboard_entity.dart';
import '../../domain/repositories/check_in_repository.dart';
import '../datasources/check_in_remote_datasource.dart';

class CheckInRepositoryImpl implements CheckInRepository {
  const CheckInRepositoryImpl(this._remoteDataSource);

  final CheckInRemoteDataSource _remoteDataSource;

  @override
  Future<ApiResult<DashboardEntity>> getDashboard() async {
    try {
      final result = await _remoteDataSource.getDashboard();
      return ApiResult.success(result);
    } catch (e) {
      return ApiResult.failure(ErrorHandler.handle(e));
    }
  }

  @override
  Future<ApiResult<CheckInEntity?>> getLatestCheckIn() async {
    try {
      final result = await _remoteDataSource.getLatestCheckIn();
      return ApiResult.success(result);
    } catch (e) {
      return ApiResult.failure(ErrorHandler.handle(e));
    }
  }

  @override
  Future<ApiResult<CheckInEntity>> submitCheckIn({
    required int mentalFatigue,
    required int resourceAllocation,
  }) async {
    try {
      final result = await _remoteDataSource.submitCheckIn(
        mentalFatigue: mentalFatigue,
        resourceAllocation: resourceAllocation,
      );
      return ApiResult.success(result);
    } catch (e) {
      return ApiResult.failure(ErrorHandler.handle(e));
    }
  }
}
