/// Parsed HTTP API error following RFC 7807 ProblemDetails.
///
/// Shape: `{ type, title, status, detail, instance, traceId, errors: { field: [messages] } }`.
class ApiException implements Exception {
  const ApiException({
    this.statusCode,
    this.type,
    this.title,
    this.detail,
    this.instance,
    this.traceId,
    this.fieldErrors = const {},
  });

  final int? statusCode;
  final String? type;
  final String? title;
  final String? detail;
  final String? instance;
  final String? traceId;
  final Map<String, List<String>> fieldErrors;

  factory ApiException.fromResponse({
    int? statusCode,
    dynamic data,
  }) {
    if (data is! Map<String, dynamic>) {
      return ApiException(statusCode: statusCode);
    }

    final parsedStatus = data['status'] is int
        ? data['status'] as int
        : statusCode;

    final rawErrors = data['errors'];
    final fieldErrors = <String, List<String>>{};
    if (rawErrors is Map) {
      for (final entry in rawErrors.entries) {
        final key = entry.key.toString();
        final value = entry.value;
        if (value is List) {
          final messages = value
              .map((item) => item?.toString().trim() ?? '')
              .where((msg) => msg.isNotEmpty)
              .toList();
          if (messages.isNotEmpty) {
            fieldErrors[key] = messages;
          }
        } else if (value is String && value.trim().isNotEmpty) {
          fieldErrors[key] = [value.trim()];
        }
      }
    }

    return ApiException(
      statusCode: parsedStatus,
      type: data['type'] as String?,
      title: data['title'] as String?,
      detail: (data['detail'] ?? data['message'] ?? data['error']) as String?,
      instance: data['instance'] as String?,
      traceId: data['traceId'] as String?,
      fieldErrors: fieldErrors,
    );
  }
}
