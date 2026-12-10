import 'package:equatable/equatable.dart';

import 'history_item_entity.dart';

class HistoryPageEntity extends Equatable {
  const HistoryPageEntity({
    required this.items,
    required this.page,
    required this.pageSize,
    required this.totalCount,
  });

  final List<HistoryItemEntity> items;
  final int page;
  final int pageSize;
  final int totalCount;

  bool get hasMore => (page * pageSize) < totalCount;

  @override
  List<Object?> get props => [items, page, pageSize, totalCount];
}
