import '../../../../core/api/api_result.dart';
import '../entities/check_in_entity.dart';
import '../entities/dashboard_entity.dart';

abstract class CheckInRepository {
  Future<ApiResult<DashboardEntity>> getDashboard();

  Future<ApiResult<CheckInEntity?>> getLatestCheckIn();

  Future<ApiResult<CheckInEntity>> submitCheckIn({
    required int mentalFatigue,
    required int resourceAllocation,
  });
}
