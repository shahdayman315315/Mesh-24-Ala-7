import 'package:flutter/material.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../check_in/domain/entities/check_in_entity.dart';
import '../sections/calculating_status_section.dart';

/// Screen shown while the burn rate prediction is being calculated.
class CalculatingView extends StatelessWidget {
  const CalculatingView({
    super.key,
    this.checkIn,
  });

  final CheckInEntity? checkIn;

  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: false,
      child: Scaffold(
        backgroundColor: AppColors.surface,
        body: SafeArea(
          child: CalculatingStatusSection(checkIn: checkIn),
        ),
      ),
    );
  }
}
