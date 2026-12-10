import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';

enum PillToggleStyle { separated, segmented }

class PillToggleOption<T> {
  const PillToggleOption({required this.value, required this.label});

  final T value;
  final String label;
}

/// Pure two-or-more option pill selector supporting separated and segmented styles.
class PillToggleSelector<T> extends StatelessWidget {
  const PillToggleSelector({
    super.key,
    required this.options,
    required this.selectedValue,
    required this.onSelected,
    this.style = PillToggleStyle.separated,
  });

  final List<PillToggleOption<T>> options;
  final T selectedValue;
  final ValueChanged<T> onSelected;
  final PillToggleStyle style;

  @override
  Widget build(BuildContext context) {
    if (style == PillToggleStyle.segmented) {
      return Container(
        padding: EdgeInsets.all(AppSpacing.gutterXs.w),
        decoration: BoxDecoration(
          color: AppColors.accentSoft,
          borderRadius: BorderRadius.circular(AppRadius.full.r),
        ),
        child: Row(
          children: options.map((option) {
            final isSelected = option.value == selectedValue;
            return Expanded(
              child: _PillOptionButton(
                label: option.label,
                isSelected: isSelected,
                unselectedColor: Colors.transparent,
                showUnselectedBorder: false,
                onTap: () => onSelected(option.value),
              ),
            );
          }).toList(),
        ),
      );
    }

    return Row(
      children: [
        for (int i = 0; i < options.length; i++) ...[
          if (i > 0) SizedBox(width: AppSpacing.gutterSm.w),
          Expanded(
            child: _PillOptionButton(
              label: options[i].label,
              isSelected: options[i].value == selectedValue,
              unselectedColor: AppColors.surfaceCard,
              showUnselectedBorder: true,
              onTap: () => onSelected(options[i].value),
            ),
          ),
        ],
      ],
    );
  }
}

class _PillOptionButton extends StatelessWidget {
  const _PillOptionButton({
    required this.label,
    required this.isSelected,
    required this.unselectedColor,
    required this.showUnselectedBorder,
    required this.onTap,
  });

  final String label;
  final bool isSelected;
  final Color unselectedColor;
  final bool showUnselectedBorder;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: AnimatedContainer(
        duration: const Duration(milliseconds: 150),
        curve: Curves.easeOut,
        height: 44.h,
        alignment: Alignment.center,
        decoration: BoxDecoration(
          color: isSelected ? AppColors.primary : unselectedColor,
          borderRadius: BorderRadius.circular(AppRadius.full.r),
          border: !isSelected && showUnselectedBorder
              ? Border.all(color: AppColors.outlineVariant, width: 1)
              : null,
        ),
        child: Text(
          label,
          style: AppTextStyle.labelMd.copyWith(
            color: isSelected ? AppColors.onPrimary : AppColors.onSurface,
            fontWeight: isSelected ? FontWeight.w600 : FontWeight.w500,
          ),
        ),
      ),
    );
  }
}
