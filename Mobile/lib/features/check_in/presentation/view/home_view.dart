import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';

import '../../../../core/di/injection_container.dart';
import '../../../prediction/presentation/cubit/prediction_cubit.dart';
import '../sections/home_dashboard_section.dart';

class HomeView extends StatelessWidget {
  const HomeView({super.key});

  @override
  Widget build(BuildContext context) {
    return BlocProvider<PredictionCubit>(
      create: (_) => sl<PredictionCubit>(),
      child: const Scaffold(body: HomeDashboardSection()),
    );
  }
}
