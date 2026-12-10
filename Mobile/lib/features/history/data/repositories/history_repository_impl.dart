import '../../../../core/api/api_result.dart';
import '../../../../core/error/error_handler.dart';
import '../../domain/entities/history_page_entity.dart';
import '../../domain/repositories/history_repository.dart';
import '../datasources/history_remote_datasource.dart';

class HistoryRepositoryImpl implements HistoryRepository {
  const HistoryRepositoryImpl(this._remoteDataSource);

  final HistoryRemoteDataSource _remoteDataSource;

  @override
  Future<ApiResult<HistoryPageEntity>> getHistoryPage({
    int page = 1,
    int pageSize = 20,
    String status = '',
  }) async {
    try {
      final result = await _remoteDataSource.getHistoryPage(
        page: page,
        pageSize: pageSize,
        status: status,
      );
      return ApiResult.success(result);
    } catch (e) {
      return ApiResult.failure(ErrorHandler.handle(e));
    }
  }
}
