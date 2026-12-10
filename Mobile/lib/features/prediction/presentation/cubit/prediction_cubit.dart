import 'package:flutter_bloc/flutter_bloc.dart';

import '../../../../core/error/error_copy.dart';
import '../../../../core/error/failures.dart';
import '../../../profile/domain/entities/work_profile_entity.dart';
import '../../domain/usecases/prediction_usecases.dart';
import 'prediction_state.dart';

class PredictionCubit extends Cubit<PredictionState> {
  PredictionCubit({
    required this._getLatestPredictionUseCase,
    required this._getCheckInPredictionUseCase,
    required this._calculatePredictionUseCase,
  }) : super(const PredictionInitial());

  final GetLatestPredictionUseCase _getLatestPredictionUseCase;
  final GetCheckInPredictionUseCase _getCheckInPredictionUseCase;
  final CalculatePredictionUseCase _calculatePredictionUseCase;

  bool _isSubmittingCheckIn = false;
  DateTime? _lastSubmitAttemptAtUtc;

  bool get isSubmittingCheckIn => _isSubmittingCheckIn;
  DateTime? get lastSubmitAttemptAtUtc => _lastSubmitAttemptAtUtc;

  Future<void> loadLatestPrediction() async {
    emit(const PredictionLoading());
    final result = await _getLatestPredictionUseCase();
    result.fold(
      onSuccess: (prediction) {
        if (prediction == null) {
          emit(const PredictionEmpty());
        } else {
          emit(PredictionSuccess(prediction));
        }
      },
      onFailure: (failure) => emit(
        PredictionError(
          failure.message,
          errorType: AppErrorType.fromFailure(failure),
        ),
      ),
    );
  }

  Future<void> loadCheckInPrediction({required String checkInId}) async {
    emit(const PredictionLoading());
    final result = await _getCheckInPredictionUseCase(checkInId: checkInId);
    result.fold(
      onSuccess: (prediction) => emit(PredictionSuccess(prediction)),
      onFailure: (failure) => emit(
        PredictionError(
          failure.message,
          errorType: AppErrorType.fromFailure(failure),
        ),
      ),
    );
  }

  Future<void> calculatePrediction({
    required int mentalFatigue,
    required int resourceAllocation,
    WorkProfileEntity? profile,
  }) async {
    if (_isSubmittingCheckIn) return;
    _isSubmittingCheckIn = true;
    final submitStartedAtUtc = DateTime.now().toUtc();
    _lastSubmitAttemptAtUtc = submitStartedAtUtc;

    emit(const PredictionLoading());
    try {
      final result = await _calculatePredictionUseCase(
        mentalFatigue: mentalFatigue,
        resourceAllocation: resourceAllocation,
        profile: profile,
      );
      result.fold(
        onSuccess: (prediction) => emit(PredictionSuccess(prediction)),
        onFailure: (failure) {
          final elapsed = DateTime.now().toUtc().difference(
            submitStartedAtUtc,
          );
          final mayHaveBeenReceived =
              failure is TimeoutFailure ||
              (failure is NetworkFailure &&
                  elapsed > const Duration(seconds: 3));
          emit(
            PredictionError(
              failure.message,
              errorType: AppErrorType.fromFailure(failure),
              mayHaveBeenReceived: mayHaveBeenReceived,
              submitStartedAtUtc: submitStartedAtUtc,
            ),
          );
        },
      );
    } finally {
      _isSubmittingCheckIn = false;
    }
  }
}
