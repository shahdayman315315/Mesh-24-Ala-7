import '../../../../core/api/api_consumer.dart';
import '../models/history_page_model.dart';
import 'history_remote_datasource.dart';

/// Real backend history datasource backed by `GET /api/check-ins`.
class HistoryRealDataSource implements HistoryRemoteDataSource {
  const HistoryRealDataSource(this._apiConsumer);

  final ApiConsumer _apiConsumer;

  @override
  Future<HistoryPageModel> getHistoryPage({
    int page = 1,
    int pageSize = 20,
    String status = '',
  }) async {
    final data = await _apiConsumer.get(
      '/api/check-ins',
      queryParameters: {
        'page': page,
        'pageSize': pageSize,
        'status': status,
      },
    );
    if (data is! Map<String, dynamic>) {
      return HistoryPageModel(
        items: const [],
        page: page,
        pageSize: pageSize,
        totalCount: 0,
      );
    }
    return HistoryPageModel.fromApiJson(data);
  }
}
