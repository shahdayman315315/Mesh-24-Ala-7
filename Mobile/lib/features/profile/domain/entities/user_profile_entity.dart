import 'package:equatable/equatable.dart';

import 'work_profile_entity.dart';

/// User profile returned by `GET /api/profile/me`.
class UserProfileEntity extends Equatable {
  const UserProfileEntity({
    required this.fullName,
    required this.email,
    this.createdAtUtc,
    this.workProfile,
  });

  final String fullName;
  final String email;
  final DateTime? createdAtUtc;
  final WorkProfileEntity? workProfile;

  bool get hasCompletedWorkProfile => workProfile != null;

  UserProfileEntity copyWith({
    String? fullName,
    String? email,
    DateTime? createdAtUtc,
    WorkProfileEntity? workProfile,
    bool clearWorkProfile = false,
  }) {
    return UserProfileEntity(
      fullName: fullName ?? this.fullName,
      email: email ?? this.email,
      createdAtUtc: createdAtUtc ?? this.createdAtUtc,
      workProfile: clearWorkProfile ? null : (workProfile ?? this.workProfile),
    );
  }

  @override
  List<Object?> get props => [fullName, email, createdAtUtc, workProfile];
}
