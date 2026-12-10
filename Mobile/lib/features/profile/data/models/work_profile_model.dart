import '../../../../core/config/app_config.dart';
import '../../domain/entities/work_profile_entity.dart';

class WorkProfileModel extends WorkProfileEntity {
  const WorkProfileModel({
    required super.gender,
    required super.companyType,
    required super.jobLevel,
    required super.workHoursPerDay,
    required super.hasWfhSetup,
    super.createdAtUtc,
    super.updatedAtUtc,
  });

  factory WorkProfileModel.fromEntity(WorkProfileEntity entity) {
    return WorkProfileModel(
      gender: entity.gender,
      companyType: entity.companyType,
      jobLevel: entity.jobLevel,
      workHoursPerDay: entity.workHoursPerDay,
      hasWfhSetup: entity.hasWfhSetup,
      createdAtUtc: entity.createdAtUtc,
      updatedAtUtc: entity.updatedAtUtc,
    );
  }

  factory WorkProfileModel.fromJson(Map<String, dynamic> json) {
    final genderValue = (json['gender'] as String? ?? 'Female')
        .trim()
        .toLowerCase();
    final companyRaw = json['companyType'] ?? json['company_type'];
    final companyValue = (companyRaw as String? ?? 'Service')
        .trim()
        .toLowerCase();
    final designationRaw = json['designation'] ?? json['job_level'];
    final workHoursRaw = json['workHoursPerDay'] ?? json['work_hours_per_day'];
    final wfhRaw = json['wfhSetupAvailable'] ?? json['has_wfh_setup'];

    final hasWfhSetup = switch (wfhRaw) {
      bool b => b,
      String s => s.trim().toLowerCase() == 'yes',
      _ => true,
    };

    return WorkProfileModel(
      gender: genderValue == 'male' ? Gender.male : Gender.female,
      companyType: companyValue == 'product'
          ? CompanyType.product
          : CompanyType.service,
      jobLevel: (designationRaw as num?)?.toInt() ?? AppConfig.defaultJobLevel,
      workHoursPerDay:
          (workHoursRaw as num?)?.toDouble() ?? AppConfig.defaultWorkHours,
      hasWfhSetup: hasWfhSetup,
      createdAtUtc: _parseUtc(json['createdAtUtc']),
      updatedAtUtc: _parseUtc(json['updatedAtUtc']),
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'gender': gender.label,
      'companyType': companyType.label,
      'designation': jobLevel,
      'workHoursPerDay': workHoursPerDay,
      'wfhSetupAvailable': hasWfhSetup ? 'Yes' : 'No',
    };
  }
}

DateTime? _parseUtc(dynamic raw) {
  if (raw is! String || raw.trim().isEmpty) return null;
  return DateTime.tryParse(raw)?.toUtc();
}
