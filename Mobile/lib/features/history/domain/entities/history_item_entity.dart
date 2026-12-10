import 'package:equatable/equatable.dart';

import '../../../prediction/domain/entities/prediction_entity.dart';

class HistoryItemEntity extends Equatable {
  const HistoryItemEntity({
    required this.id,
    required this.burnRate,
    required this.level,
    required this.topFactor,
    required this.recordedAt,
    this.processingStatus = 'Completed',
    this.mentalFatigueScore,
    this.resourceAllocation,
    this.prediction,
  });

  final String id;
  final double? burnRate;
  final BurnRateLevel? level;
  final String topFactor;
  final DateTime recordedAt;
  final String processingStatus;
  final double? mentalFatigueScore;
  final int? resourceAllocation;
  final PredictionEntity? prediction;

  bool get isCompleted => processingStatus == 'Completed';
  bool get hasCompletedScore => isCompleted && burnRate != null;

  @override
  List<Object?> get props => [
    id,
    burnRate,
    level,
    topFactor,
    recordedAt,
    processingStatus,
    mentalFatigueScore,
    resourceAllocation,
    prediction,
  ];
}
