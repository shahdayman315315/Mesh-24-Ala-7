import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';

/// Six-digit numeric OTP input styled with Steady's flat card boxes.
class OtpCodeInput extends StatefulWidget {
  const OtpCodeInput({
    super.key,
    required this.controller,
    this.enabled = true,
    this.errorText,
    this.validator,
    this.onChanged,
    this.onSubmitted,
  });

  final TextEditingController controller;
  final bool enabled;
  final String? errorText;
  final String? Function(String?)? validator;
  final ValueChanged<String>? onChanged;
  final ValueChanged<String>? onSubmitted;

  @override
  State<OtpCodeInput> createState() => _OtpCodeInputState();
}

class _OtpCodeInputState extends State<OtpCodeInput> {
  final FocusNode _focusNode = FocusNode();

  @override
  void initState() {
    super.initState();
    _focusNode.addListener(_handleFocusOrTextChange);
    widget.controller.addListener(_handleFocusOrTextChange);
  }

  @override
  void dispose() {
    _focusNode.removeListener(_handleFocusOrTextChange);
    widget.controller.removeListener(_handleFocusOrTextChange);
    _focusNode.dispose();
    super.dispose();
  }

  void _handleFocusOrTextChange() {
    if (mounted) {
      setState(() {});
    }
  }

  void _requestFocus() {
    if (!widget.enabled) return;
    _focusNode.requestFocus();
  }

  @override
  Widget build(BuildContext context) {
    final code = widget.controller.text;

    return FormField<String>(
      initialValue: code,
      validator: (_) => widget.validator?.call(widget.controller.text),
      builder: (fieldState) {
        final effectiveError = widget.errorText ?? fieldState.errorText;
        final hasError = effectiveError != null && effectiveError.isNotEmpty;

        return Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            GestureDetector(
              onTap: _requestFocus,
              behavior: HitTestBehavior.opaque,
              child: Stack(
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: List.generate(6, (index) {
                      final char = index < code.length ? code[index] : '';
                      final isActive =
                          _focusNode.hasFocus &&
                          (index == code.length ||
                              (code.length == 6 && index == 5));
                      return _OtpDigitBox(
                        digit: char,
                        isActive: isActive,
                        hasError: hasError,
                        enabled: widget.enabled,
                      );
                    }),
                  ),
                  Positioned.fill(
                    child: IgnorePointer(
                      child: Opacity(
                        opacity: 0,
                        child: TextField(
                          controller: widget.controller,
                          focusNode: _focusNode,
                          enabled: widget.enabled,
                          keyboardType: TextInputType.number,
                          textInputAction: TextInputAction.done,
                          autofillHints: const [AutofillHints.oneTimeCode],
                          inputFormatters: [
                            FilteringTextInputFormatter.digitsOnly,
                            LengthLimitingTextInputFormatter(6),
                          ],
                          onChanged: (value) {
                            fieldState.didChange(value);
                            widget.onChanged?.call(value);
                          },
                          onSubmitted: widget.onSubmitted,
                        ),
                      ),
                    ),
                  ),
                ],
              ),
            ),
            if (hasError) ...[
              SizedBox(height: AppSpacing.gutterSm.h),
              Text(
                effectiveError,
                style: AppTextStyle.labelSm.copyWith(color: AppColors.increase),
              ),
            ],
          ],
        );
      },
    );
  }
}

class _OtpDigitBox extends StatelessWidget {
  const _OtpDigitBox({
    required this.digit,
    required this.isActive,
    required this.hasError,
    required this.enabled,
  });

  final String digit;
  final bool isActive;
  final bool hasError;
  final bool enabled;

  @override
  Widget build(BuildContext context) {
    final borderColor = hasError
        ? AppColors.increase
        : (isActive ? AppColors.primary : AppColors.outlineVariant);
    final borderWidth = (isActive || hasError) ? 1.5 : 1.0;

    return AnimatedContainer(
      duration: const Duration(milliseconds: 150),
      width: 48.w,
      height: 56.h,
      alignment: Alignment.center,
      decoration: BoxDecoration(
        color: enabled ? AppColors.surfaceCard : AppColors.surface,
        borderRadius: BorderRadius.circular(AppRadius.lg.r),
        border: Border.all(color: borderColor, width: borderWidth),
      ),
      child: Text(
        digit,
        style: AppTextStyle.headlineMd.copyWith(
          color: AppColors.onSurface,
        ),
      ),
    );
  }
}
