import 'package:flutter_bloc/flutter_bloc.dart';

import '../../../../core/error/error_copy.dart';
import '../../domain/entities/history_item_entity.dart';
import '../../domain/usecases/get_history_usecase.dart';
import 'history_state.dart';

class HistoryCubit extends Cubit<HistoryState> {
  HistoryCubit({required this._getHistoryUseCase})
    : super(const HistoryInitial());

  static const int _pageSize = 20;

  final GetHistoryUseCase _getHistoryUseCase;
  int _requestGeneration = 0;

  Future<void> loadHistory() async {
    final generation = ++_requestGeneration;
    if (state is! HistorySuccess) {
      emit(const HistoryLoading());
    }

    final result = await _getHistoryUseCase(
      page: 1,
      pageSize: _pageSize,
    );
    if (generation != _requestGeneration) return;

    await result.fold(
      onSuccess: (page1) async {
        if (page1.items.isEmpty) {
          emit(const HistoryEmpty());
          return;
        }

        final initialChartItems = _buildChartItems(page1.items);
        final needsMoreForChart = page1.items.length < page1.totalCount;

        emit(
          HistorySuccess(
            items: page1.items,
            chartItems: initialChartItems,
            currentPage: page1.page,
            totalCount: page1.totalCount,
            isLoadingChart: needsMoreForChart,
          ),
        );

        if (needsMoreForChart) {
          await _loadAllChartPages(
            generation: generation,
            firstPageItems: page1.items,
            totalCount: page1.totalCount,
          );
        }
      },
      onFailure: (failure) async {
        emit(
          HistoryError(
            failure.message,
            errorType: AppErrorType.fromFailure(failure),
          ),
        );
      },
    );
  }

  Future<void> _loadAllChartPages({
    required int generation,
    required List<HistoryItemEntity> firstPageItems,
    required int totalCount,
  }) async {
    final allItems = List<HistoryItemEntity>.of(firstPageItems);
    var nextPage = 2;

    while (allItems.length < totalCount) {
      if (generation != _requestGeneration) return;
      final pageResult = await _getHistoryUseCase(
        page: nextPage,
        pageSize: _pageSize,
      );
      if (generation != _requestGeneration) return;

      var shouldBreak = false;
      pageResult.fold(
        onSuccess: (pageData) {
          if (pageData.items.isEmpty) {
            shouldBreak = true;
            return;
          }
          allItems.addAll(pageData.items);
          nextPage++;
        },
        onFailure: (_) {
          shouldBreak = true;
        },
      );
      if (shouldBreak) break;
    }

    if (generation != _requestGeneration) return;
    final current = state;
    if (current is! HistorySuccess) return;

    emit(
      current.copyWith(
        chartItems: _buildChartItems(allItems),
        isLoadingChart: false,
      ),
    );
  }

  Future<void> loadMore() async {
    final current = state;
    if (current is! HistorySuccess) return;
    if (current.isLoadingMore || !current.hasMore) return;

    final generation = _requestGeneration;
    emit(current.copyWith(isLoadingMore: true, loadMoreError: false));

    final nextPage = current.currentPage + 1;
    final result = await _getHistoryUseCase(
      page: nextPage,
      pageSize: _pageSize,
    );
    if (generation != _requestGeneration) return;

    final latest = state;
    if (latest is! HistorySuccess) return;

    result.fold(
      onSuccess: (pageData) {
        final existingIds = latest.items.map((item) => item.id).toSet();
        final newItems = pageData.items
            .where((item) => !existingIds.contains(item.id))
            .toList();
        emit(
          latest.copyWith(
            items: [...latest.items, ...newItems],
            currentPage: pageData.page,
            totalCount: pageData.totalCount,
            isLoadingMore: false,
            loadMoreError: false,
          ),
        );
      },
      onFailure: (_) {
        emit(latest.copyWith(isLoadingMore: false, loadMoreError: true));
      },
    );
  }

  List<HistoryItemEntity> _buildChartItems(List<HistoryItemEntity> source) {
    final completed = source.where((item) => item.hasCompletedScore).toList()
      ..sort((a, b) => a.recordedAt.compareTo(b.recordedAt));
    return completed;
  }
}
