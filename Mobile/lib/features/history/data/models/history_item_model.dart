import '../../../prediction/data/models/prediction_model.dart';
import '../../../prediction/domain/entities/prediction_entity.dart';
import '../../domain/entities/history_item_entity.dart';

class HistoryItemModel extends HistoryItemEntity {
  const HistoryItemModel({
    required super.id,
    required super.burnRate,
    required super.level,
    required super.topFactor,
    required super.recordedAt,
    super.processingStatus = 'Completed',
    super.mentalFatigueScore,
    super.resourceAllocation,
    super.prediction,
  });

  factory HistoryItemModel.fromPrediction(PredictionModel prediction) {
    final topFactor = _resolveTopFactor(prediction.shapFactors);
    return HistoryItemModel(
      id: prediction.id,
      burnRate: prediction.burnRate,
      level: BurnRateLevel.fromScore(prediction.burnRate),
      topFactor: topFactor,
      recordedAt: prediction.createdAt,
      processingStatus: 'Completed',
      mentalFatigueScore: prediction.mentalFatigue,
      resourceAllocation: prediction.resourceAllocation,
      prediction: prediction,
    );
  }

  factory HistoryItemModel.fromApiJson(Map<String, dynamic> json) {
    final id = json['checkInId']?.toString() ?? json['id']?.toString() ?? '';
    final recordedAt =
        DateTime.tryParse(
          (json['submittedAtUtc'] as String? ?? '').trim(),
        )?.toLocal() ??
        DateTime.now();
    final processingStatus =
        (json['processingStatus'] as String? ?? 'Completed').trim();
    final burnRate = (json['burnRateScore'] as num?)?.toDouble();
    final level = burnRate != null ? BurnRateLevel.fromScore(burnRate) : null;
    final topFactorDisplayName =
        (json['topFactorDisplayName'] as String? ?? '').trim();
    final topFactorFallback = (json['topFactor'] as String? ?? '').trim();
    final topFactor = topFactorDisplayName.isNotEmpty
        ? topFactorDisplayName
        : topFactorFallback;

    return HistoryItemModel(
      id: id,
      burnRate: burnRate,
      level: level,
      topFactor: topFactor,
      recordedAt: recordedAt,
      processingStatus: processingStatus,
      mentalFatigueScore: (json['mentalFatigueScore'] as num?)?.toDouble(),
      resourceAllocation: (json['resourceAllocation'] as num?)?.toInt(),
    );
  }

  factory HistoryItemModel.fromJson(Map<String, dynamic> json) {
    final burnRate = (json['burn_rate'] as num?)?.toDouble();
    final recordedAt =
        DateTime.tryParse(json['recorded_at'] as String? ?? '') ??
        DateTime.now();
    final id = json['id'] as String? ?? '';
    final predictionJson = json['prediction'];
    final prediction = predictionJson is Map<String, dynamic>
        ? PredictionModel.fromJson(predictionJson)
        : null;

    return HistoryItemModel(
      id: id,
      burnRate: burnRate,
      level: burnRate != null ? BurnRateLevel.fromScore(burnRate) : null,
      topFactor: json['top_factor'] as String? ?? '',
      recordedAt: recordedAt,
      prediction: prediction,
    );
  }

  static String _resolveTopFactor(List<ShapFactorEntity> factors) {
    if (factors.isEmpty) return '';
    var top = factors.first;
    for (final factor in factors.skip(1)) {
      if (factor.contribution.abs() > top.contribution.abs()) {
        top = factor;
      }
    }
    return top.featureName;
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'burn_rate': burnRate,
      'level': level?.name,
      'top_factor': topFactor,
      'recorded_at': recordedAt.toIso8601String(),
      'processing_status': processingStatus,
    };
  }
}
