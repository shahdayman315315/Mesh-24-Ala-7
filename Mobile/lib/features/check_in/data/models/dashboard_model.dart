import '../../../prediction/data/models/prediction_model.dart';
import '../../domain/entities/dashboard_entity.dart';
import 'check_in_model.dart';

class DashboardModel extends DashboardEntity {
  const DashboardModel({
    super.latestCheckIn,
    super.latestPrediction,
    super.previousPrediction,
    super.burnRateScoreDifference,
  });

  factory DashboardModel.fromApiJson(Map<String, dynamic> json) {
    final diff = (json['burnRateScoreDifference'] as num?)?.toDouble();

    final rawLatestCheckIn = json['latestCheckIn'];
    final latestCheckIn = rawLatestCheckIn is Map<String, dynamic>
        ? CheckInModel.fromApiJson(rawLatestCheckIn)
        : null;

    final rawLatestPrediction = json['latestPrediction'];
    final latestPrediction = rawLatestPrediction is Map<String, dynamic>
        ? PredictionModel.fromApiJson(
            rawLatestPrediction,
            deltaFromLastWeek: diff,
          )
        : null;

    final rawPreviousPrediction = json['previousPrediction'];
    final previousPrediction = rawPreviousPrediction is Map<String, dynamic>
        ? PredictionModel.fromApiJson(rawPreviousPrediction)
        : null;

    return DashboardModel(
      latestCheckIn: latestCheckIn,
      latestPrediction: latestPrediction,
      previousPrediction: previousPrediction,
      burnRateScoreDifference: diff,
    );
  }
}
