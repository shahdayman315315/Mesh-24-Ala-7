import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:mesh24/core/theme/app_colors.dart';
import 'package:mesh24/core/theme/app_spacing.dart';

/// Renders the existing BrandLogoBadge mark (rounded-square accent badge with
/// primary-colored semi-circular gauge and needle) at high resolution.
class _BrandMarkPainter extends CustomPainter {
  const _BrandMarkPainter({
    required this.badgeFraction,
    this.backgroundColor,
  });

  final double badgeFraction;
  final Color? backgroundColor;

  @override
  void paint(Canvas canvas, Size size) {
    if (backgroundColor != null) {
      canvas.drawRect(
        Offset.zero & size,
        Paint()..color = backgroundColor!,
      );
    }

    final badgeSize = size.width * badgeFraction;
    // Match BrandLogoBadge proportions (default size 76, borderRadius AppRadius.xl).
    final badgeRadius = badgeSize * (AppRadius.xl / 76.0);
    final badgeRect = RRect.fromRectAndRadius(
      Rect.fromCenter(
        center: Offset(size.width / 2, size.height / 2),
        width: badgeSize,
        height: badgeSize,
      ),
      Radius.circular(badgeRadius),
    );

    canvas.drawRRect(
      badgeRect,
      Paint()
        ..color = AppColors.accent
        ..isAntiAlias = true,
    );

    // Match BrandLogoBadge inner gauge size (size * 0.42).
    final gaugeSize = badgeSize * 0.42;
    final gaugeLeft = (size.width - gaugeSize) / 2;
    final gaugeTop = (size.height - gaugeSize) / 2;

    final gaugePaint = Paint()
      ..color = AppColors.primary
      ..style = PaintingStyle.stroke
      ..strokeWidth = gaugeSize * 0.11
      ..strokeCap = StrokeCap.round
      ..isAntiAlias = true;

    final center = Offset(
      gaugeLeft + gaugeSize / 2,
      gaugeTop + gaugeSize * 0.64,
    );
    final radius = gaugeSize * 0.44;
    final arcRect = Rect.fromCircle(center: center, radius: radius);

    // Semi-circular gauge arc from left to right.
    canvas.drawArc(arcRect, math.pi, math.pi, false, gaugePaint);

    // Needle tilted slightly to the right.
    final needleEnd = Offset(
      center.dx + radius * 0.52 * math.cos(-math.pi / 4),
      center.dy + radius * 0.52 * math.sin(-math.pi / 4),
    );
    canvas.drawLine(center, needleEnd, gaugePaint);
  }

  @override
  bool shouldRepaint(covariant _BrandMarkPainter oldDelegate) =>
      oldDelegate.badgeFraction != badgeFraction ||
      oldDelegate.backgroundColor != backgroundColor;
}

Future<void> _renderToPng({
  required CustomPainter painter,
  required int dimension,
  required String outputPath,
}) async {
  final recorder = ui.PictureRecorder();
  final size = Size(dimension.toDouble(), dimension.toDouble());
  final canvas = Canvas(recorder, Offset.zero & size);

  painter.paint(canvas, size);

  final picture = recorder.endRecording();
  final image = await picture.toImage(dimension, dimension);
  final byteData = await image.toByteData(format: ui.ImageByteFormat.png);

  image.dispose();
  picture.dispose();

  expect(byteData, isNotNull);

  final file = File(outputPath);
  await file.parent.create(recursive: true);
  await file.writeAsBytes(byteData!.buffer.asUint8List(), flush: true);

  expect(file.existsSync(), isTrue);
  expect(file.lengthSync(), greaterThan(0));
}

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  test('generates app_icon.png and splash_logo.png', () async {
    // 1024x1024 opaque app icon with badge inside the central 66% safe zone.
    await _renderToPng(
      painter: const _BrandMarkPainter(
        badgeFraction: 0.55,
        backgroundColor: AppColors.primary,
      ),
      dimension: 1024,
      outputPath: 'assets/branding/app_icon.png',
    );

    // 512x512 transparent-background mark for native splash.
    await _renderToPng(
      painter: const _BrandMarkPainter(
        badgeFraction: 0.875,
      ),
      dimension: 512,
      outputPath: 'assets/branding/splash_logo.png',
    );
  });
}
