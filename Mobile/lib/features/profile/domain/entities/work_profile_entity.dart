import 'package:equatable/equatable.dart';

/// Only Female and Male are supported per product requirements.
enum Gender {
  female('Female'),
  male('Male');

  const Gender(this.label);
  final String label;
}

enum CompanyType {
  service('Service'),
  product('Product');

  const CompanyType(this.label);
  final String label;
}

class WorkProfileEntity extends Equatable {
  const WorkProfileEntity({
    required this.gender,
    required this.companyType,
    required this.jobLevel,
    required this.workHoursPerDay,
    required this.hasWfhSetup,
    this.createdAtUtc,
    this.updatedAtUtc,
  });

  final Gender gender;
  final CompanyType companyType;
  final int jobLevel;
  final double workHoursPerDay;
  final bool hasWfhSetup;
  final DateTime? createdAtUtc;
  final DateTime? updatedAtUtc;

  WorkProfileEntity copyWith({
    Gender? gender,
    CompanyType? companyType,
    int? jobLevel,
    double? workHoursPerDay,
    bool? hasWfhSetup,
    DateTime? createdAtUtc,
    DateTime? updatedAtUtc,
  }) {
    return WorkProfileEntity(
      gender: gender ?? this.gender,
      companyType: companyType ?? this.companyType,
      jobLevel: jobLevel ?? this.jobLevel,
      workHoursPerDay: workHoursPerDay ?? this.workHoursPerDay,
      hasWfhSetup: hasWfhSetup ?? this.hasWfhSetup,
      createdAtUtc: createdAtUtc ?? this.createdAtUtc,
      updatedAtUtc: updatedAtUtc ?? this.updatedAtUtc,
    );
  }

  @override
  List<Object?> get props => [
    gender,
    companyType,
    jobLevel,
    workHoursPerDay,
    hasWfhSetup,
    createdAtUtc,
    updatedAtUtc,
  ];
}
