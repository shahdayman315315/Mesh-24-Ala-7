import 'package:fl_chart/fl_chart.dart';
import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/utils/date_formatter.dart';
import '../../../../core/widgets/app_card.dart';
import '../../../prediction/domain/entities/prediction_entity.dart';
import '../../domain/entities/history_item_entity.dart';

/// Line chart card plotting completed burn rate check-ins chronologically.
class HistoryTrendChart extends StatelessWidget {
  const HistoryTrendChart({
    super.key,
    required this.items,
    this.onPointTap,
  });

  /// Completed check-ins; sorted ascending by `submittedAtUtc` (oldest to newest).
  final List<HistoryItemEntity> items;
  final ValueChanged<HistoryItemEntity>? onPointTap;

  @override
  Widget build(BuildContext context) {
    final completed = items.where((item) => item.hasCompletedScore).toList()
      ..sort((a, b) => a.recordedAt.compareTo(b.recordedAt));

    if (completed.isEmpty) return const SizedBox.shrink();

    final spots = <FlSpot>[
      for (int i = 0; i < completed.length; i++)
        FlSpot(
          i.toDouble(),
          (completed[i].burnRate! * 100).clamp(0.0, 100.0),
        ),
    ];

    final isSinglePoint = spots.length == 1;
    final minX = isSinglePoint ? -0.5 : 0.0;
    final maxX = isSinglePoint ? 0.5 : (spots.length - 1).toDouble();
    final labelStep = completed.length <= 4 ? 1 : (completed.length / 4).ceil();

    return AppCard(
      padding: EdgeInsets.fromLTRB(
        AppSpacing.gutterSm.w,
        AppSpacing.gutterMd.h,
        AppSpacing.gutterMd.w,
        AppSpacing.gutterSm.h,
      ),
      child: SizedBox(
        height: 196.h,
        width: double.infinity,
        child: LineChart(
          LineChartData(
            minX: minX,
            maxX: maxX,
            minY: 0,
            maxY: 100,
            clipData: const FlClipData.none(),
            gridData: FlGridData(
              show: true,
              drawVerticalLine: false,
              horizontalInterval: 25,
              getDrawingHorizontalLine: (_) => const FlLine(
                color: AppColors.outlineVariant,
                strokeWidth: 1,
              ),
            ),
            borderData: FlBorderData(show: false),
            titlesData: FlTitlesData(
              topTitles: const AxisTitles(
                sideTitles: SideTitles(showTitles: false),
              ),
              rightTitles: const AxisTitles(
                sideTitles: SideTitles(showTitles: false),
              ),
              leftTitles: AxisTitles(
                sideTitles: SideTitles(
                  showTitles: true,
                  interval: 25,
                  reservedSize: 42.w,
                  getTitlesWidget: (value, meta) {
                    if (value % 25 != 0) return const SizedBox.shrink();
                    return SideTitleWidget(
                      meta: meta,
                      space: 6.w,
                      child: Text(
                        '${value.toInt()}%',
                        style: AppTextStyle.labelSm,
                      ),
                    );
                  },
                ),
              ),
              bottomTitles: AxisTitles(
                sideTitles: SideTitles(
                  showTitles: true,
                  interval: 1,
                  reservedSize: 28.h,
                  getTitlesWidget: (value, meta) {
                    final index = value.round();
                    if ((value - index).abs() > 0.01) {
                      return const SizedBox.shrink();
                    }
                    if (index < 0 || index >= completed.length) {
                      return const SizedBox.shrink();
                    }
                    final isLast = index == completed.length - 1;
                    if (!isSinglePoint &&
                        index % labelStep != 0 &&
                        !isLast) {
                      return const SizedBox.shrink();
                    }
                    return SideTitleWidget(
                      meta: meta,
                      space: 8.h,
                      child: Text(
                        DateFormatter.monthDay(completed[index].recordedAt),
                        style: AppTextStyle.labelSm,
                      ),
                    );
                  },
                ),
              ),
            ),
            lineTouchData: LineTouchData(
              handleBuiltInTouches: true,
              touchCallback: (event, response) {
                if (event is! FlTapUpEvent) return;
                final touched = response?.lineBarSpots;
                if (touched == null || touched.isEmpty) return;
                final index = touched.first.spotIndex;
                if (index >= 0 && index < completed.length) {
                  onPointTap?.call(completed[index]);
                }
              },
              touchTooltipData: LineTouchTooltipData(
                getTooltipColor: (_) => AppColors.primary,
                tooltipBorderRadius: BorderRadius.circular(AppRadius.sm.r),
                getTooltipItems: (touchedSpots) {
                  return touchedSpots.map((spot) {
                    final index = spot.spotIndex;
                    if (index < 0 || index >= completed.length) return null;
                    final item = completed[index];
                    final percentText =
                        '${(item.burnRate! * 100).toStringAsFixed(2)}%';
                    final dateText = DateFormatter.monthDay(item.recordedAt);
                    return LineTooltipItem(
                      '$dateText\n$percentText',
                      AppTextStyle.labelSm.copyWith(
                        color: AppColors.surfaceWhite,
                        fontWeight: FontWeight.w600,
                      ),
                    );
                  }).toList();
                },
              ),
            ),
            lineBarsData: [
              LineChartBarData(
                spots: spots,
                isCurved: false,
                color: AppColors.primary,
                barWidth: 2.2,
                isStrokeCapRound: true,
                belowBarData: BarAreaData(
                  show: spots.length >= 2,
                  color: AppColors.accentSoft.withValues(alpha: 0.45),
                ),
                dotData: FlDotData(
                  show: true,
                  getDotPainter: (spot, percent, barData, index) {
                    final item = completed[index];
                    final level =
                        item.level ??
                        BurnRateLevel.fromScore(item.burnRate ?? 0.0);
                    return FlDotCirclePainter(
                      radius: isSinglePoint ? 5.5.r : 4.2.r,
                      color: _dotColorForLevel(level),
                      strokeWidth: 2,
                      strokeColor: AppColors.primary,
                    );
                  },
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Color _dotColorForLevel(BurnRateLevel level) {
    switch (level) {
      case BurnRateLevel.low:
        return AppColors.decrease;
      case BurnRateLevel.moderate:
        return AppColors.accent;
      case BurnRateLevel.high:
        return AppColors.increase;
    }
  }
}
