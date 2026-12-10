import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import 'core/config/app_config.dart';
import 'core/di/injection_container.dart';
import 'core/router/routes.dart';
import 'core/theme/app_theme.dart';
import 'features/auth/presentation/cubit/auth_cubit.dart';
import 'features/check_in/presentation/cubit/check_in_cubit.dart';
import 'features/history/presentation/cubit/history_cubit.dart';
import 'features/prediction/presentation/cubit/prediction_cubit.dart';
import 'features/profile/presentation/cubit/profile_cubit.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  await initDependencies();
  runApp(const SteadyApp());
}

class SteadyApp extends StatelessWidget {
  const SteadyApp({super.key});

  @override
  Widget build(BuildContext context) {
    return ScreenUtilInit(
      designSize: const Size(390, 844),
      minTextAdapt: true,
      splitScreenMode: true,
      builder: (context, child) {
        return MultiBlocProvider(
          providers: [
            BlocProvider<AuthCubit>(create: (_) => sl<AuthCubit>()),
            BlocProvider<ProfileCubit>(create: (_) => sl<ProfileCubit>()),
            BlocProvider<CheckInCubit>(create: (_) => sl<CheckInCubit>()),
            BlocProvider<PredictionCubit>(
              create: (_) => sl<PredictionCubit>(),
            ),
            BlocProvider<HistoryCubit>(create: (_) => sl<HistoryCubit>()),
          ],
          child: MaterialApp.router(
            title: AppConfig.appName,
            debugShowCheckedModeBanner: false,
            theme: AppTheme.lightTheme,
            routerConfig: AppRouter.router,
          ),
        );
      },
    );
  }
}
