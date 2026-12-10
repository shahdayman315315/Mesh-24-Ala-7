import 'package:flutter/material.dart';

import '../sections/work_profile_form_section.dart';

class WorkProfileView extends StatelessWidget {
  const WorkProfileView({super.key});

  @override
  Widget build(BuildContext context) {
    return const Scaffold(body: WorkProfileFormSection());
  }
}
