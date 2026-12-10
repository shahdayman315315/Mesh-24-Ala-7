import '../../../../core/api/api_result.dart';
import '../entities/history_page_entity.dart';

abstract class HistoryRepository {
  Future<ApiResult<HistoryPageEntity>> getHistoryPage({
    int page = 1,
    int pageSize = 20,
    String status = '',
  });
}
