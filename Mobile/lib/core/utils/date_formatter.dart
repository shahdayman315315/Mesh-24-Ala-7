/// Lightweight date formatting helpers without hardcoded UI strings.
class DateFormatter {
  DateFormatter._();

  static const List<String> _months = [
    'Jan',
    'Feb',
    'Mar',
    'Apr',
    'May',
    'Jun',
    'Jul',
    'Aug',
    'Sep',
    'Oct',
    'Nov',
    'Dec',
  ];

  /// Returns a concise readable date without weekday (e.g. "Dec 13").
  static String monthDay(DateTime date) {
    final local = date.toLocal();
    final month = _months[(local.month - 1).clamp(0, 11)];
    return '$month ${local.day}';
  }

  /// Returns a calm relative label for a past check-in date.
  static String relativeCheckInLabel(DateTime date) {
    final now = DateTime.now();
    final today = DateTime(now.year, now.month, now.day);
    final target = DateTime(
      date.toLocal().year,
      date.toLocal().month,
      date.toLocal().day,
    );
    final days = today.difference(target).inDays;

    if (days <= 0) return 'From your check-in today';
    if (days == 1) return 'From your check-in yesterday';
    return 'From your check-in $days days ago';
  }

  /// Returns a concise relative day label ("today", "yesterday", or "Dec 13").
  static String relativeDayLabel(DateTime date) {
    final now = DateTime.now();
    final today = DateTime(now.year, now.month, now.day);
    final target = DateTime(
      date.toLocal().year,
      date.toLocal().month,
      date.toLocal().day,
    );
    final days = today.difference(target).inDays;

    if (days <= 0) return 'today';
    if (days == 1) return 'yesterday';
    return monthDay(date);
  }

  /// Returns a sentence-case date label for history items without weekday names.
  static String historyDate(DateTime date) {
    final now = DateTime.now();
    final today = DateTime(now.year, now.month, now.day);
    final target = DateTime(
      date.toLocal().year,
      date.toLocal().month,
      date.toLocal().day,
    );
    final days = today.difference(target).inDays;

    if (days <= 0) return 'Today';
    if (days == 1) return 'Yesterday';
    return monthDay(date);
  }

  /// Returns a local date and time label for history rows (e.g. "Today · 8:10 PM").
  static String historyDateTime(DateTime date) {
    final local = date.toLocal();
    final datePart = historyDate(local);
    final hour12 = local.hour % 12 == 0 ? 12 : local.hour % 12;
    final minute = local.minute.toString().padLeft(2, '0');
    final period = local.hour >= 12 ? 'PM' : 'AM';
    return '$datePart · $hour12:$minute $period';
  }

  /// Returns time-of-day greeting without hardcoding user names.
  static String greetingForHour(int hour) {
    if (hour < 12) return 'Good morning,';
    if (hour < 17) return 'Good afternoon,';
    return 'Good evening,';
  }
}
