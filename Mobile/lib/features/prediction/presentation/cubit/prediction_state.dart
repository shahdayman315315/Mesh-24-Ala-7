import 'package:equatable/equatable.dart';

import '../../../../core/error/error_copy.dart';
import '../../domain/entities/prediction_entity.dart';

sealed class PredictionState extends Equatable {
  const PredictionState();

  @override
  List<Object?> get props => [];
}

final class PredictionInitial extends PredictionState {
  const PredictionInitial();
}

final class PredictionLoading extends PredictionState {
  const PredictionLoading();
}

final class PredictionSuccess extends PredictionState {
  const PredictionSuccess(this.prediction);

  final PredictionEntity prediction;

  @override
  List<Object?> get props => [prediction];
}

final class PredictionEmpty extends PredictionState {
  const PredictionEmpty();
}

final class PredictionError extends PredictionState {
  const PredictionError(
    this.message, {
    this.errorType = AppErrorType.generic,
    this.mayHaveBeenReceived = false,
    this.submitStartedAtUtc,
  });

  final String message;
  final AppErrorType errorType;
  final bool mayHaveBeenReceived;
  final DateTime? submitStartedAtUtc;

  @override
  List<Object?> get props => [
    message,
    errorType,
    mayHaveBeenReceived,
    submitStartedAtUtc,
  ];
}
