import 'package:equatable/equatable.dart';

import '../../../../core/error/error_copy.dart';
import '../../domain/entities/history_item_entity.dart';

sealed class HistoryState extends Equatable {
  const HistoryState();

  @override
  List<Object?> get props => [];
}

final class HistoryInitial extends HistoryState {
  const HistoryInitial();
}

final class HistoryLoading extends HistoryState {
  const HistoryLoading();
}

final class HistorySuccess extends HistoryState {
  const HistorySuccess({
    required this.items,
    required this.chartItems,
    required this.currentPage,
    required this.totalCount,
    this.isLoadingMore = false,
    this.isLoadingChart = false,
    this.loadMoreError = false,
  });

  /// Paginated check-in items ordered newest to oldest.
  final List<HistoryItemEntity> items;

  /// Completed check-in items across all pages, ordered oldest to newest.
  final List<HistoryItemEntity> chartItems;

  final int currentPage;
  final int totalCount;
  final bool isLoadingMore;
  final bool isLoadingChart;
  final bool loadMoreError;

  bool get hasMore => items.length < totalCount;

  HistorySuccess copyWith({
    List<HistoryItemEntity>? items,
    List<HistoryItemEntity>? chartItems,
    int? currentPage,
    int? totalCount,
    bool? isLoadingMore,
    bool? isLoadingChart,
    bool? loadMoreError,
  }) {
    return HistorySuccess(
      items: items ?? this.items,
      chartItems: chartItems ?? this.chartItems,
      currentPage: currentPage ?? this.currentPage,
      totalCount: totalCount ?? this.totalCount,
      isLoadingMore: isLoadingMore ?? this.isLoadingMore,
      isLoadingChart: isLoadingChart ?? this.isLoadingChart,
      loadMoreError: loadMoreError ?? this.loadMoreError,
    );
  }

  @override
  List<Object?> get props => [
    items,
    chartItems,
    currentPage,
    totalCount,
    isLoadingMore,
    isLoadingChart,
    loadMoreError,
  ];
}

final class HistoryEmpty extends HistoryState {
  const HistoryEmpty();
}

final class HistoryError extends HistoryState {
  const HistoryError(
    this.message, {
    this.errorType = AppErrorType.generic,
  });

  final String message;
  final AppErrorType errorType;

  @override
  List<Object?> get props => [message, errorType];
}
