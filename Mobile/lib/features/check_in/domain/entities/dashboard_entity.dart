import 'package:equatable/equatable.dart';

import '../../../prediction/domain/entities/prediction_entity.dart';
import 'check_in_entity.dart';

/// Aggregated dashboard snapshot returned by `GET /api/dashboard`.
class DashboardEntity extends Equatable {
  const DashboardEntity({
    this.latestCheckIn,
    this.latestPrediction,
    this.previousPrediction,
    this.burnRateScoreDifference,
  });

  final CheckInEntity? latestCheckIn;
  final PredictionEntity? latestPrediction;
  final PredictionEntity? previousPrediction;
  final double? burnRateScoreDifference;

  @override
  List<Object?> get props => [
    latestCheckIn,
    latestPrediction,
    previousPrediction,
    burnRateScoreDifference,
  ];
}
