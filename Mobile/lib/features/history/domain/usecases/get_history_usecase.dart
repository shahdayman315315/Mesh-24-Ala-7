import '../../../../core/api/api_result.dart';
import '../entities/history_page_entity.dart';
import '../repositories/history_repository.dart';

class GetHistoryUseCase {
  const GetHistoryUseCase(this._repository);

  final HistoryRepository _repository;

  Future<ApiResult<HistoryPageEntity>> call({
    int page = 1,
    int pageSize = 20,
    String status = '',
  }) {
    return _repository.getHistoryPage(
      page: page,
      pageSize: pageSize,
      status: status,
    );
  }
}
