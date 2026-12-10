import '../../../prediction/data/models/prediction_model.dart';
import '../../domain/entities/check_in_entity.dart';

class CheckInModel extends CheckInEntity {
  const CheckInModel({
    required super.id,
    required super.mentalFatigue,
    required super.resourceAllocation,
    required super.submittedAt,
    super.processingStatus,
    super.prediction,
  });

  factory CheckInModel.fromJson(Map<String, dynamic> json) {
    return CheckInModel(
      id: json['id'] as String? ?? '',
      mentalFatigue: json['mental_fatigue'] as int? ?? 0,
      resourceAllocation: json['resource_allocation'] as int? ?? 1,
      submittedAt:
          DateTime.tryParse(json['submitted_at'] as String? ?? '') ??
          DateTime.now(),
    );
  }

  factory CheckInModel.fromApiJson(Map<String, dynamic> json) {
    final checkInId =
        json['checkInId']?.toString() ?? json['id']?.toString() ?? '';
    final submittedAt =
        DateTime.tryParse(json['submittedAtUtc'] as String? ?? '')?.toLocal() ??
        DateTime.now();
    final mentalFatigueDouble =
        (json['mentalFatigueScore'] as num?)?.toDouble() ?? 0.0;
    final resourceAllocation =
        (json['resourceAllocation'] as num?)?.toInt() ?? 1;
    final processingStatus = json['processingStatus'] as String?;

    final rawPrediction = json['prediction'];
    final prediction = rawPrediction is Map<String, dynamic>
        ? PredictionModel.fromApiJson(
            rawPrediction,
            checkInId: checkInId,
            submittedAt: submittedAt,
            mentalFatigue: mentalFatigueDouble,
            resourceAllocation: resourceAllocation,
          )
        : null;

    return CheckInModel(
      id: checkInId,
      mentalFatigue: mentalFatigueDouble.round(),
      resourceAllocation: resourceAllocation,
      submittedAt: submittedAt,
      processingStatus: processingStatus,
      prediction: prediction,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'mental_fatigue': mentalFatigue,
      'resource_allocation': resourceAllocation,
      'submitted_at': submittedAt.toIso8601String(),
    };
  }
}
