import '../../../../core/api/api_result.dart';
import '../entities/dashboard_entity.dart';
import '../repositories/check_in_repository.dart';

class GetDashboardUseCase {
  const GetDashboardUseCase(this._repository);

  final CheckInRepository _repository;

  Future<ApiResult<DashboardEntity>> call() {
    return _repository.getDashboard();
  }
}
