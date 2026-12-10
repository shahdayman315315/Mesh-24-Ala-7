import 'package:dio/dio.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:get_it/get_it.dart';

import '../../features/auth/data/datasources/auth_real_datasource.dart';
import '../../features/auth/data/datasources/auth_remote_datasource.dart';
import '../../features/auth/data/repositories/auth_repository_impl.dart';
import '../../features/auth/domain/repositories/auth_repository.dart';
import '../../features/auth/domain/usecases/auth_usecases.dart';
import '../../features/auth/presentation/cubit/auth_cubit.dart';
import '../../features/check_in/data/datasources/check_in_real_datasource.dart';
import '../../features/check_in/data/datasources/check_in_remote_datasource.dart';
import '../../features/check_in/data/repositories/check_in_repository_impl.dart';
import '../../features/check_in/domain/repositories/check_in_repository.dart';
import '../../features/check_in/domain/usecases/get_check_in_availability_usecase.dart';
import '../../features/check_in/domain/usecases/get_dashboard_usecase.dart';
import '../../features/check_in/domain/usecases/submit_check_in_usecase.dart';
import '../../features/check_in/presentation/cubit/check_in_cubit.dart';
import '../../features/history/data/datasources/history_real_datasource.dart';
import '../../features/history/data/datasources/history_remote_datasource.dart';
import '../../features/history/data/repositories/history_repository_impl.dart';
import '../../features/history/domain/repositories/history_repository.dart';
import '../../features/history/domain/usecases/get_history_usecase.dart';
import '../../features/history/presentation/cubit/history_cubit.dart';
import '../../features/prediction/data/datasources/prediction_real_datasource.dart';
import '../../features/prediction/data/datasources/prediction_remote_datasource.dart';
import '../../features/prediction/data/repositories/prediction_repository_impl.dart';
import '../../features/prediction/domain/repositories/prediction_repository.dart';
import '../../features/prediction/domain/usecases/prediction_usecases.dart';
import '../../features/prediction/presentation/cubit/prediction_cubit.dart';
import '../../features/profile/data/datasources/profile_real_datasource.dart';
import '../../features/profile/data/datasources/profile_remote_datasource.dart';
import '../../features/profile/data/repositories/profile_repository_impl.dart';
import '../../features/profile/domain/repositories/profile_repository.dart';
import '../../features/profile/domain/usecases/profile_usecases.dart';
import '../../features/profile/presentation/cubit/profile_cubit.dart';
import '../api/api_consumer.dart';
import '../api/auth_interceptor.dart';
import '../api/dio_consumer.dart';
import '../router/routes.dart';
import '../storage/token_storage.dart';

final GetIt sl = GetIt.instance;

/// Initializes all app dependencies.
Future<void> initDependencies() async {
  // Core
  sl.registerLazySingleton<TokenStorage>(
    () => TokenStorage(const FlutterSecureStorage()),
  );
  sl.registerLazySingleton<Dio>(() => Dio());
  sl.registerLazySingleton<AuthInterceptor>(
    () => AuthInterceptor(
      dio: sl<Dio>(),
      tokenStorage: sl<TokenStorage>(),
      onSessionExpired: () => AppRouter.router.goNamed(AppRoutes.signInName),
    ),
  );
  sl.registerLazySingleton<ApiConsumer>(
    () => DioConsumer(sl<Dio>(), authInterceptor: sl<AuthInterceptor>()),
  );

  // DataSources
  sl.registerLazySingleton<AuthRemoteDataSource>(
    () => AuthRealDataSource(sl<ApiConsumer>(), sl<TokenStorage>()),
  );
  sl.registerLazySingleton<ProfileRemoteDataSource>(
    () => ProfileRealDataSource(sl<ApiConsumer>()),
  );
  sl.registerLazySingleton<CheckInRemoteDataSource>(
    () => CheckInRealDataSource(sl<ApiConsumer>()),
  );
  sl.registerLazySingleton<PredictionRemoteDataSource>(
    () => PredictionRealDataSource(sl<ApiConsumer>()),
  );
  sl.registerLazySingleton<HistoryRemoteDataSource>(
    () => HistoryRealDataSource(sl<ApiConsumer>()),
  );

  // Repositories
  sl.registerLazySingleton<AuthRepository>(
    () => AuthRepositoryImpl(sl<AuthRemoteDataSource>()),
  );
  sl.registerLazySingleton<ProfileRepository>(
    () => ProfileRepositoryImpl(sl<ProfileRemoteDataSource>()),
  );
  sl.registerLazySingleton<CheckInRepository>(
    () => CheckInRepositoryImpl(sl<CheckInRemoteDataSource>()),
  );
  sl.registerLazySingleton<PredictionRepository>(
    () => PredictionRepositoryImpl(sl<PredictionRemoteDataSource>()),
  );
  sl.registerLazySingleton<HistoryRepository>(
    () => HistoryRepositoryImpl(sl<HistoryRemoteDataSource>()),
  );

  // UseCases - Auth
  sl.registerLazySingleton(() => SignInUseCase(sl<AuthRepository>()));
  sl.registerLazySingleton(() => CreateAccountUseCase(sl<AuthRepository>()));
  sl.registerLazySingleton(() => ForgotPasswordUseCase(sl<AuthRepository>()));
  sl.registerLazySingleton(() => VerifyResetOtpUseCase(sl<AuthRepository>()));
  sl.registerLazySingleton(() => ResetPasswordUseCase(sl<AuthRepository>()));
  sl.registerLazySingleton(() => SignOutUseCase(sl<AuthRepository>()));
  sl.registerLazySingleton(() => GetCurrentUserUseCase(sl<AuthRepository>()));

  // UseCases - Profile
  sl.registerLazySingleton(() => GetMyProfileUseCase(sl<ProfileRepository>()));
  sl.registerLazySingleton(() => GetWorkProfileUseCase(sl<ProfileRepository>()));
  sl.registerLazySingleton(
    () => SaveWorkProfileUseCase(sl<ProfileRepository>()),
  );
  sl.registerLazySingleton(
    () => UpdateWorkProfileUseCase(sl<ProfileRepository>()),
  );

  // UseCases - Check-in
  sl.registerLazySingleton(
    () => GetDashboardUseCase(sl<CheckInRepository>()),
  );
  sl.registerLazySingleton(
    () => GetCheckInAvailabilityUseCase(sl<CheckInRepository>()),
  );
  sl.registerLazySingleton(() => SubmitCheckInUseCase(sl<CheckInRepository>()));

  // UseCases - Prediction
  sl.registerLazySingleton(
    () => GetLatestPredictionUseCase(sl<PredictionRepository>()),
  );
  sl.registerLazySingleton(
    () => GetCheckInPredictionUseCase(sl<PredictionRepository>()),
  );
  sl.registerLazySingleton(
    () => CalculatePredictionUseCase(sl<PredictionRepository>()),
  );

  // UseCases - History
  sl.registerLazySingleton(() => GetHistoryUseCase(sl<HistoryRepository>()));

  // Cubits
  sl.registerFactory(
    () => AuthCubit(
      signInUseCase: sl<SignInUseCase>(),
      createAccountUseCase: sl<CreateAccountUseCase>(),
      forgotPasswordUseCase: sl<ForgotPasswordUseCase>(),
      verifyResetOtpUseCase: sl<VerifyResetOtpUseCase>(),
      resetPasswordUseCase: sl<ResetPasswordUseCase>(),
      signOutUseCase: sl<SignOutUseCase>(),
      getCurrentUserUseCase: sl<GetCurrentUserUseCase>(),
    ),
  );
  sl.registerFactory(
    () => ProfileCubit(
      getMyProfileUseCase: sl<GetMyProfileUseCase>(),
      saveWorkProfileUseCase: sl<SaveWorkProfileUseCase>(),
      updateWorkProfileUseCase: sl<UpdateWorkProfileUseCase>(),
    ),
  );
  sl.registerFactory(
    () => CheckInCubit(
      getCheckInAvailabilityUseCase: sl<GetCheckInAvailabilityUseCase>(),
      getDashboardUseCase: sl<GetDashboardUseCase>(),
      submitCheckInUseCase: sl<SubmitCheckInUseCase>(),
    ),
  );
  sl.registerFactory(
    () => PredictionCubit(
      getLatestPredictionUseCase: sl<GetLatestPredictionUseCase>(),
      getCheckInPredictionUseCase: sl<GetCheckInPredictionUseCase>(),
      calculatePredictionUseCase: sl<CalculatePredictionUseCase>(),
    ),
  );
  sl.registerFactory(
    () => HistoryCubit(getHistoryUseCase: sl<GetHistoryUseCase>()),
  );
}
