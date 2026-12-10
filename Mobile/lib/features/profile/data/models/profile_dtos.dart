import '../../domain/entities/user_profile_entity.dart';
import '../../domain/entities/work_profile_entity.dart';
import 'work_profile_model.dart';

/// Request DTO for `POST /api/work-profile` and `PUT /api/work-profile/me`.
class WorkProfileRequestDto {
  const WorkProfileRequestDto({
    required this.gender,
    required this.companyType,
    required this.designation,
    required this.workHoursPerDay,
    required this.wfhSetupAvailable,
  });

  factory WorkProfileRequestDto.fromEntity(WorkProfileEntity entity) {
    return WorkProfileRequestDto(
      gender: entity.gender.label,
      companyType: entity.companyType.label,
      designation: entity.jobLevel,
      workHoursPerDay: entity.workHoursPerDay,
      wfhSetupAvailable: entity.hasWfhSetup ? 'Yes' : 'No',
    );
  }

  final String gender;
  final String companyType;
  final int designation;
  final double workHoursPerDay;
  final String wfhSetupAvailable;

  Map<String, dynamic> toJson() {
    return {
      'gender': gender,
      'companyType': companyType,
      'designation': designation,
      'workHoursPerDay': workHoursPerDay,
      'wfhSetupAvailable': wfhSetupAvailable,
    };
  }
}

/// Response model for `GET /api/profile/me`.
class UserProfileModel extends UserProfileEntity {
  const UserProfileModel({
    required super.fullName,
    required super.email,
    super.createdAtUtc,
    super.workProfile,
  });

  factory UserProfileModel.fromJson(Map<String, dynamic> json) {
    final rawWorkProfile = json['workProfile'];
    final workProfile = rawWorkProfile is Map<String, dynamic>
        ? WorkProfileModel.fromJson(rawWorkProfile)
        : null;

    final rawCreatedAt = json['createdAtUtc'];
    final createdAtUtc = rawCreatedAt is String && rawCreatedAt.trim().isNotEmpty
        ? DateTime.tryParse(rawCreatedAt)?.toUtc()
        : null;

    return UserProfileModel(
      fullName: json['fullName'] as String? ?? '',
      email: json['email'] as String? ?? '',
      createdAtUtc: createdAtUtc,
      workProfile: workProfile,
    );
  }
}
