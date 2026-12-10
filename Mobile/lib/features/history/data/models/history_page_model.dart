import '../../domain/entities/history_page_entity.dart';
import 'history_item_model.dart';

class HistoryPageModel extends HistoryPageEntity {
  const HistoryPageModel({
    required super.items,
    required super.page,
    required super.pageSize,
    required super.totalCount,
  });

  factory HistoryPageModel.fromApiJson(Map<String, dynamic> json) {
    final rawItems = json['items'] as List<dynamic>? ?? const [];
    final items = rawItems
        .whereType<Map<String, dynamic>>()
        .map(HistoryItemModel.fromApiJson)
        .toList();
    final page = (json['page'] as num?)?.toInt() ?? 1;
    final pageSize = (json['pageSize'] as num?)?.toInt() ?? 20;
    final totalCount = (json['totalCount'] as num?)?.toInt() ?? items.length;

    return HistoryPageModel(
      items: items,
      page: page,
      pageSize: pageSize,
      totalCount: totalCount,
    );
  }
}
