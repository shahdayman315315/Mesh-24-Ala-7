import 'dart:convert';

/// Parsed identity claims extracted from a JWT access token payload.
class JwtClaims {
  const JwtClaims({
    this.userId = '',
    this.name = '',
    this.email = '',
  });

  final String userId;
  final String name;
  final String email;
}

/// Decodes JWT payload claims (`name`, `email`, `sub`) without throwing.
class JwtPayloadParser {
  JwtPayloadParser._();

  static JwtClaims parse(String? token) {
    if (token == null || token.trim().isEmpty) {
      return const JwtClaims();
    }

    try {
      final parts = token.split('.');
      if (parts.length != 3) return const JwtClaims();

      final normalized = base64Url.normalize(parts[1]);
      final decoded = utf8.decode(base64Url.decode(normalized));
      final payload = jsonDecode(decoded);
      if (payload is! Map<String, dynamic>) return const JwtClaims();

      final name = _readClaim(payload, const [
        'name',
        'unique_name',
        'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name',
      ]);
      final email = _readClaim(payload, const [
        'email',
        'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress',
      ]);
      final userId = _readClaim(payload, const [
        'sub',
        'nameid',
        'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier',
      ]);

      return JwtClaims(userId: userId, name: name, email: email);
    } catch (_) {
      return const JwtClaims();
    }
  }

  static String _readClaim(Map<String, dynamic> payload, List<String> keys) {
    for (final key in keys) {
      final value = payload[key];
      if (value is String && value.trim().isNotEmpty) {
        return value.trim();
      }
    }
    return '';
  }
}
