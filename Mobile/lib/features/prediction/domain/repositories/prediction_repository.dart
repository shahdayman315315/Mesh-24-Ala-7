import '../../../../core/api/api_result.dart';
import '../../../profile/domain/entities/work_profile_entity.dart';
import '../entities/prediction_entity.dart';

abstract class PredictionRepository {
  Future<ApiResult<PredictionEntity?>> getLatestPrediction();

  Future<ApiResult<PredictionEntity>> getCheckInPrediction({
    required String checkInId,
  });

  Future<ApiResult<PredictionEntity>> calculatePrediction({
    required int mentalFatigue,
    required int resourceAllocation,
    WorkProfileEntity? profile,
  });
}
