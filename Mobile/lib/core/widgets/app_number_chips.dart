import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../theme/app_colors.dart';
import '../theme/app_spacing.dart';
import '../theme/app_text_style.dart';

/// Selectable number chips (default 1 to 10, configurable for e.g. 0 to 5).
///
/// When [chipsPerRow] is `null`, chips flow in a single evenly-spaced row.
/// When [chipsPerRow] is set, chips are arranged in aligned rows of that size.
class AppNumberChips extends StatelessWidget {
  const AppNumberChips({
    super.key,
    required this.selectedValue,
    required this.onSelected,
    this.min = 1,
    this.max = 10,
    this.chipsPerRow,
    this.lowLabel,
    this.highLabel,
  });

  final int? selectedValue;
  final ValueChanged<int> onSelected;
  final int min;
  final int max;
  final int? chipsPerRow;
  final String? lowLabel;
  final String? highLabel;

  @override
  Widget build(BuildContext context) {
    final values = List<int>.generate(max - min + 1, (index) => min + index);
    final perRow = chipsPerRow;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      mainAxisSize: MainAxisSize.min,
      children: [
        if (perRow == null || perRow <= 0)
          Wrap(
            spacing: AppSpacing.gutterSm.w,
            runSpacing: AppSpacing.gutterSm.h,
            alignment: WrapAlignment.spaceBetween,
            children: values.map((value) {
              return _NumberChipItem(
                value: value,
                isSelected: selectedValue == value,
                onTap: () => onSelected(value),
              );
            }).toList(),
          )
        else ...[
          for (int row = 0; row < (values.length / perRow).ceil(); row++) ...[
            if (row > 0) SizedBox(height: AppSpacing.gutterSm.h),
            Row(
              children: [
                for (int col = 0; col < perRow; col++)
                  Expanded(
                    child: (row * perRow + col) < values.length
                        ? Center(
                            child: _NumberChipItem(
                              value: values[row * perRow + col],
                              isSelected:
                                  selectedValue == values[row * perRow + col],
                              onTap: () =>
                                  onSelected(values[row * perRow + col]),
                            ),
                          )
                        : const SizedBox.shrink(),
                  ),
              ],
            ),
          ],
        ],
        if (lowLabel != null || highLabel != null) ...[
          SizedBox(height: AppSpacing.gutterSm.h),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(lowLabel ?? '', style: AppTextStyle.labelSm),
              Text(highLabel ?? '', style: AppTextStyle.labelSm),
            ],
          ),
        ],
      ],
    );
  }
}

class _NumberChipItem extends StatelessWidget {
  const _NumberChipItem({
    required this.value,
    required this.isSelected,
    required this.onTap,
  });

  final int value;
  final bool isSelected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: AnimatedContainer(
        duration: const Duration(milliseconds: 150),
        curve: Curves.easeOut,
        width: 34.w,
        height: 34.w,
        alignment: Alignment.center,
        decoration: BoxDecoration(
          color: isSelected ? AppColors.primary : AppColors.surfaceCard,
          shape: BoxShape.circle,
          border: Border.all(
            color: isSelected ? AppColors.primary : AppColors.outlineVariant,
            width: 1,
          ),
        ),
        child: Text(
          '$value',
          style: AppTextStyle.labelSm.copyWith(
            color: isSelected ? AppColors.onPrimary : AppColors.onSurface,
            fontWeight: FontWeight.w600,
          ),
        ),
      ),
    );
  }
}
