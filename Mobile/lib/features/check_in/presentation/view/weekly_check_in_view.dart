import 'package:flutter/material.dart';

import '../sections/weekly_check_in_section.dart';

class WeeklyCheckInView extends StatelessWidget {
  const WeeklyCheckInView({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Weekly check-in')),
      body: const WeeklyCheckInSection(),
    );
  }
}
