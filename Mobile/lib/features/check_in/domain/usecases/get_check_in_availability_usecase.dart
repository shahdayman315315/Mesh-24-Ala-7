import '../../../../core/api/api_result.dart';
import '../../../../core/config/app_config.dart';
import '../entities/check_in_entity.dart';
import '../entities/dashboard_entity.dart';
import '../repositories/check_in_repository.dart';

/// Determines whether the weekly check-in is open or waiting based on a rolling
/// [AppConfig.checkInIntervalDays]-day interval from the latest successful
/// prediction's submission timestamp.
class GetCheckInAvailabilityUseCase {
  const GetCheckInAvailabilityUseCase(this._repository);

  final CheckInRepository _repository;

  Future<ApiResult<CheckInAvailabilityEntity>> call({DateTime? now}) async {
    final current = now ?? DateTime.now();
    final dashboardResult = await _repository.getDashboard();
    return dashboardResult.fold(
      onSuccess: (dashboard) =>
          ApiResult.success(computeAvailability(dashboard, now: current)),
      onFailure: ApiResult.failure,
    );
  }

  /// Computes check-in availability strictly from [dashboard.latestPrediction].
  /// A failed/processing [dashboard.latestCheckIn] never locks the check-in.
  static CheckInAvailabilityEntity computeAvailability(
    DashboardEntity dashboard, {
    DateTime? now,
  }) {
    final current = now ?? DateTime.now();
    final latestPrediction = dashboard.latestPrediction;
    if (latestPrediction == null) {
      return const CheckInAvailabilityEntity(
        isOpen: true,
        nextOpenDate: null,
        hasSubmittedRecently: false,
      );
    }

    final anchorDate =
        latestPrediction.submittedAt ?? latestPrediction.createdAt;
    final nextOpenDate = anchorDate.add(
      const Duration(days: AppConfig.checkInIntervalDays),
    );
    final isOpen = !current.isBefore(nextOpenDate);

    return CheckInAvailabilityEntity(
      isOpen: isOpen,
      nextOpenDate: nextOpenDate,
      hasSubmittedRecently: !isOpen,
      lastSubmittedAt: anchorDate,
    );
  }
}
