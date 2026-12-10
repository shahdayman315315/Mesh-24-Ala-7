import 'package:equatable/equatable.dart';

import '../../../../core/config/app_config.dart';

enum BurnRateLevel {
  low('Low'),
  moderate('Moderate'),
  high('High');

  const BurnRateLevel(this.label);
  final String label;

  static BurnRateLevel fromScore(double score) {
    if (score < AppConfig.burnRateLowThreshold) return BurnRateLevel.low;
    if (score < AppConfig.burnRateHighThreshold) return BurnRateLevel.moderate;
    return BurnRateLevel.high;
  }
}

class ShapFactorEntity extends Equatable {
  const ShapFactorEntity({
    required this.featureName,
    required this.contribution,
    required this.explanation,
    this.direction,
    this.displayOrder = 0,
  });

  final String featureName;
  final double contribution;
  final String explanation;
  final String? direction;
  final int displayOrder;

  bool get isIncrease {
    if (direction == 'increases_prediction') return true;
    if (direction == 'decreases_prediction') return false;
    return contribution >= 0;
  }

  @override
  List<Object?> get props => [
    featureName,
    contribution,
    explanation,
    direction,
    displayOrder,
  ];
}

class PredictionEntity extends Equatable {
  const PredictionEntity({
    required this.id,
    required this.burnRate,
    required this.level,
    required this.createdAt,
    required this.shapFactors,
    this.submittedAt,
    this.deltaFromLastWeek,
    this.mentalFatigue,
    this.resourceAllocation,
    this.modelNote,
  });

  final String id;
  final double burnRate;
  final BurnRateLevel level;
  final DateTime createdAt;
  final DateTime? submittedAt;
  final List<ShapFactorEntity> shapFactors;
  final double? deltaFromLastWeek;
  final double? mentalFatigue;
  final int? resourceAllocation;
  final String? modelNote;

  @override
  List<Object?> get props => [
    id,
    burnRate,
    level,
    createdAt,
    submittedAt,
    shapFactors,
    deltaFromLastWeek,
    mentalFatigue,
    resourceAllocation,
    modelNote,
  ];
}
