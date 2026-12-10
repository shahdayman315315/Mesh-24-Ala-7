import '../../../../core/api/api_consumer.dart';
import '../models/check_in_model.dart';
import '../models/dashboard_model.dart';
import 'check_in_remote_datasource.dart';

/// Real backend datasource for `POST /api/check-ins` and `GET /api/dashboard`.
class CheckInRealDataSource implements CheckInRemoteDataSource {
  const CheckInRealDataSource(this._apiConsumer);

  final ApiConsumer _apiConsumer;

  @override
  Future<DashboardModel> getDashboard() async {
    final data = await _apiConsumer.get('/api/dashboard');
    if (data is! Map<String, dynamic>) {
      return const DashboardModel();
    }
    return DashboardModel.fromApiJson(data);
  }

  @override
  Future<CheckInModel?> getLatestCheckIn() async {
    final dashboard = await getDashboard();
    final latest = dashboard.latestCheckIn;
    return latest is CheckInModel ? latest : null;
  }

  @override
  Future<CheckInModel> submitCheckIn({
    required int mentalFatigue,
    required int resourceAllocation,
  }) async {
    final data = await _apiConsumer.post(
      '/api/check-ins',
      data: {
        'mentalFatigueScore': mentalFatigue.toDouble(),
        'resourceAllocation': resourceAllocation,
      },
    );
    return CheckInModel.fromApiJson(data as Map<String, dynamic>);
  }
}
