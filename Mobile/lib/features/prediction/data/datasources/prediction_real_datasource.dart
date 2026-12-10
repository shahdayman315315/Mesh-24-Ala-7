import '../../../../core/api/api_consumer.dart';
import '../../../../core/config/app_config.dart';
import '../../../../core/error/failures.dart';
import '../../../check_in/data/models/check_in_model.dart';
import '../../../check_in/data/models/dashboard_model.dart';
import '../../../profile/domain/entities/work_profile_entity.dart';
import '../models/prediction_model.dart';
import 'prediction_remote_datasource.dart';

/// Real backend prediction datasource backed by `GET /api/dashboard` and
/// `POST /api/check-ins`.
class PredictionRealDataSource implements PredictionRemoteDataSource {
  const PredictionRealDataSource(this._apiConsumer);

  final ApiConsumer _apiConsumer;

  @override
  Future<PredictionModel?> getLatestPrediction() async {
    final data = await _apiConsumer.get('/api/dashboard');
    if (data is! Map<String, dynamic>) return null;
    final dashboard = DashboardModel.fromApiJson(data);
    final latest = dashboard.latestPrediction;
    if (latest == null) return null;
    if (latest.shapFactors.isEmpty && latest.id.isNotEmpty) {
      return getCheckInPrediction(checkInId: latest.id);
    }
    return latest is PredictionModel ? latest : null;
  }

  @override
  Future<PredictionModel> getCheckInPrediction({
    required String checkInId,
  }) async {
    final data = await _apiConsumer.get('/api/check-ins/$checkInId');
    return _extractCompletedPrediction(data);
  }

  @override
  Future<PredictionModel> calculatePrediction({
    required int mentalFatigue,
    required int resourceAllocation,
    WorkProfileEntity? profile,
  }) async {
    final data = await _apiConsumer.post(
      '/api/check-ins',
      data: {
        'mentalFatigueScore': mentalFatigue.toDouble(),
        'resourceAllocation': resourceAllocation,
      },
      receiveTimeout: AppConfig.checkInSubmitReceiveTimeout,
    );
    return _extractCompletedPrediction(data);
  }

  PredictionModel _extractCompletedPrediction(dynamic data) {
    if (data is! Map<String, dynamic>) {
      throw const ServerFailure(
        message: 'Something went wrong on our side. Please try again.',
      );
    }
    final checkIn = CheckInModel.fromApiJson(data);
    final prediction = checkIn.prediction;
    if (checkIn.processingStatus != 'Completed' || prediction == null) {
      throw const ServerFailure(
        message: 'We could not generate your estimate right now. Please try again.',
      );
    }
    return prediction is PredictionModel
        ? prediction
        : PredictionModel(
            id: prediction.id,
            burnRate: prediction.burnRate,
            level: prediction.level,
            createdAt: prediction.createdAt,
            submittedAt: prediction.submittedAt,
            shapFactors: prediction.shapFactors,
            deltaFromLastWeek: prediction.deltaFromLastWeek,
            mentalFatigue: prediction.mentalFatigue,
            resourceAllocation: prediction.resourceAllocation,
            modelNote: prediction.modelNote,
          );
  }
}
