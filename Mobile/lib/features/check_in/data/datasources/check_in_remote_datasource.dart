import '../models/check_in_model.dart';
import '../models/dashboard_model.dart';

abstract class CheckInRemoteDataSource {
  Future<DashboardModel> getDashboard();

  Future<CheckInModel?> getLatestCheckIn();

  Future<CheckInModel> submitCheckIn({
    required int mentalFatigue,
    required int resourceAllocation,
  });
}
