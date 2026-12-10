import '../../domain/entities/prediction_entity.dart';

class ShapFactorModel extends ShapFactorEntity {
  const ShapFactorModel({
    required super.featureName,
    required super.contribution,
    required super.explanation,
    super.direction,
    super.displayOrder,
  });

  factory ShapFactorModel.fromJson(Map<String, dynamic> json) {
    return ShapFactorModel(
      featureName: json['feature_name'] as String? ?? '',
      contribution: (json['contribution'] as num?)?.toDouble() ?? 0.0,
      explanation: json['explanation'] as String? ?? '',
    );
  }

  factory ShapFactorModel.fromApiJson(Map<String, dynamic> json) {
    return ShapFactorModel(
      featureName: (json['displayName'] as String? ?? '').trim(),
      contribution: (json['shapValue'] as num?)?.toDouble() ?? 0.0,
      explanation: '',
      direction: json['direction'] as String?,
      displayOrder: (json['displayOrder'] as num?)?.toInt() ?? 0,
    );
  }

  static bool isExcludedFeature(Map<String, dynamic> json) {
    final feature = (json['feature'] as String? ?? '')
        .trim()
        .toLowerCase()
        .replaceAll(RegExp(r'[\s_-]+'), '');
    final displayName = (json['displayName'] as String? ?? '')
        .trim()
        .toLowerCase()
        .replaceAll(RegExp(r'[\s_-]+'), '');
    return feature == 'workhoursperday' || displayName == 'workhoursperday';
  }

  Map<String, dynamic> toJson() {
    return {
      'feature_name': featureName,
      'contribution': contribution,
      'explanation': explanation,
    };
  }
}

class PredictionModel extends PredictionEntity {
  const PredictionModel({
    required super.id,
    required super.burnRate,
    required super.level,
    required super.createdAt,
    required super.shapFactors,
    super.submittedAt,
    super.deltaFromLastWeek,
    super.mentalFatigue,
    super.resourceAllocation,
    super.modelNote,
  });

  factory PredictionModel.fromJson(Map<String, dynamic> json) {
    final burnRate = (json['burn_rate'] as num?)?.toDouble() ?? 0.0;
    final factorsJson = json['shap_factors'] as List<dynamic>? ?? const [];

    return PredictionModel(
      id: json['id'] as String? ?? '',
      burnRate: burnRate,
      level: BurnRateLevel.fromScore(burnRate),
      createdAt:
          DateTime.tryParse(json['created_at'] as String? ?? '') ??
          DateTime.now(),
      deltaFromLastWeek: (json['delta_from_last_week'] as num?)?.toDouble(),
      mentalFatigue: (json['mental_fatigue'] as num?)?.toDouble(),
      resourceAllocation: (json['resource_allocation'] as num?)?.toInt(),
      shapFactors: factorsJson
          .map((e) => ShapFactorModel.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }

  factory PredictionModel.fromApiJson(
    Map<String, dynamic> json, {
    String? checkInId,
    DateTime? submittedAt,
    double? mentalFatigue,
    int? resourceAllocation,
    double? deltaFromLastWeek,
  }) {
    final burnRate = (json['burnRateScore'] as num?)?.toDouble() ?? 0.0;
    final parsedSubmittedAt =
        _parseDate(json['submittedAtUtc']) ?? submittedAt;
    final parsedCreatedAt =
        _parseDate(json['createdAtUtc']) ??
        parsedSubmittedAt ??
        DateTime.now();

    final rawExplanations = json['explanations'];
    final factors = <ShapFactorModel>[];
    if (rawExplanations is List) {
      for (final item in rawExplanations) {
        if (item is Map<String, dynamic> &&
            !ShapFactorModel.isExcludedFeature(item)) {
          factors.add(ShapFactorModel.fromApiJson(item));
        }
      }
      factors.sort((a, b) => a.displayOrder.compareTo(b.displayOrder));
    }

    final rawNote = (json['modelNote'] as String?)?.trim();

    return PredictionModel(
      id:
          json['checkInId']?.toString() ??
          checkInId ??
          json['id']?.toString() ??
          '',
      burnRate: burnRate,
      level: BurnRateLevel.fromScore(burnRate),
      createdAt: parsedCreatedAt,
      submittedAt: parsedSubmittedAt,
      deltaFromLastWeek: deltaFromLastWeek,
      mentalFatigue:
          (json['mentalFatigueScore'] as num?)?.toDouble() ?? mentalFatigue,
      resourceAllocation:
          (json['resourceAllocation'] as num?)?.toInt() ?? resourceAllocation,
      modelNote: (rawNote != null && rawNote.isNotEmpty) ? rawNote : null,
      shapFactors: factors,
    );
  }

  static DateTime? _parseDate(dynamic raw) {
    if (raw is! String || raw.trim().isEmpty) return null;
    return DateTime.tryParse(raw.trim())?.toLocal();
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'burn_rate': burnRate,
      'level': level.name,
      'created_at': createdAt.toIso8601String(),
      'delta_from_last_week': deltaFromLastWeek,
      'mental_fatigue': mentalFatigue,
      'resource_allocation': resourceAllocation,
      'shap_factors': shapFactors
          .map(
            (e) => ShapFactorModel(
              featureName: e.featureName,
              contribution: e.contribution,
              explanation: e.explanation,
            ).toJson(),
          )
          .toList(),
    };
  }
}
