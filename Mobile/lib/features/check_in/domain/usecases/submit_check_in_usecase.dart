import '../../../../core/api/api_result.dart';
import '../../../../core/config/app_config.dart';
import '../../../../core/error/failures.dart';
import '../entities/check_in_entity.dart';
import '../repositories/check_in_repository.dart';

class SubmitCheckInUseCase {
  const SubmitCheckInUseCase(this._repository);

  final CheckInRepository _repository;

  Future<ApiResult<CheckInEntity>> call({
    required int mentalFatigue,
    required int resourceAllocation,
  }) async {
    if (mentalFatigue < AppConfig.mentalFatigueMin ||
        mentalFatigue > AppConfig.mentalFatigueMax) {
      return ApiResult.failure(
        ValidationFailure(
          message:
              'Mental fatigue must be between ${AppConfig.mentalFatigueMin} '
              'and ${AppConfig.mentalFatigueMax}.',
        ),
      );
    }

    if (resourceAllocation < AppConfig.resourceAllocationMin ||
        resourceAllocation > AppConfig.resourceAllocationMax) {
      return ApiResult.failure(
        ValidationFailure(
          message:
              'Resource allocation must be between '
              '${AppConfig.resourceAllocationMin} and '
              '${AppConfig.resourceAllocationMax}.',
        ),
      );
    }

    return _repository.submitCheckIn(
      mentalFatigue: mentalFatigue,
      resourceAllocation: resourceAllocation,
    );
  }
}
