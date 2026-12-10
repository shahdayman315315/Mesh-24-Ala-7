import 'package:equatable/equatable.dart';

import '../../domain/entities/check_in_entity.dart';
import '../../domain/entities/dashboard_entity.dart';

sealed class CheckInState extends Equatable {
  const CheckInState();

  @override
  List<Object?> get props => [];
}

final class CheckInInitial extends CheckInState {
  const CheckInInitial();
}

final class CheckInLoading extends CheckInState {
  const CheckInLoading();
}

final class CheckInSuccess extends CheckInState {
  const CheckInSuccess({
    required this.availability,
    this.dashboard,
    this.submittedCheckIn,
  });

  final CheckInAvailabilityEntity availability;
  final DashboardEntity? dashboard;
  final CheckInEntity? submittedCheckIn;

  @override
  List<Object?> get props => [availability, dashboard, submittedCheckIn];
}

final class CheckInEmpty extends CheckInState {
  const CheckInEmpty();
}

final class CheckInError extends CheckInState {
  const CheckInError(this.message);

  final String message;

  @override
  List<Object?> get props => [message];
}
