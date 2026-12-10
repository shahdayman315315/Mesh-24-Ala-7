import '../models/history_page_model.dart';

abstract class HistoryRemoteDataSource {
  Future<HistoryPageModel> getHistoryPage({
    int page = 1,
    int pageSize = 20,
    String status = '',
  });
}
