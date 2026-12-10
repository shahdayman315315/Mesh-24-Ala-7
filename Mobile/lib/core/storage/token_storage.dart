import 'package:flutter_secure_storage/flutter_secure_storage.dart';

/// Immutable snapshot of stored authentication tokens and their UTC expiries.
class StoredTokens {
  const StoredTokens({
    required this.accessToken,
    required this.accessTokenExpiresAtUtc,
    required this.refreshToken,
    required this.refreshTokenExpiresAtUtc,
  });

  final String accessToken;
  final DateTime accessTokenExpiresAtUtc;
  final String refreshToken;
  final DateTime refreshTokenExpiresAtUtc;

  static const Duration _expirySkew = Duration(seconds: 30);

  bool get isAccessTokenExpired =>
      DateTime.now().toUtc().isAfter(accessTokenExpiresAtUtc.subtract(_expirySkew));

  bool get isRefreshTokenExpired =>
      DateTime.now().toUtc().isAfter(refreshTokenExpiresAtUtc);
}

/// Securely persists access/refresh tokens and their UTC expiration timestamps.
class TokenStorage {
  TokenStorage(this._storage);

  final FlutterSecureStorage _storage;

  static const String _accessTokenKey = 'auth_access_token';
  static const String _accessExpiryKey = 'auth_access_token_expires_at_utc';
  static const String _refreshTokenKey = 'auth_refresh_token';
  static const String _refreshExpiryKey = 'auth_refresh_token_expires_at_utc';

  Future<void> saveTokens({
    required String accessToken,
    required DateTime accessTokenExpiresAtUtc,
    required String refreshToken,
    required DateTime refreshTokenExpiresAtUtc,
  }) async {
    await Future.wait([
      _storage.write(key: _accessTokenKey, value: accessToken),
      _storage.write(
        key: _accessExpiryKey,
        value: accessTokenExpiresAtUtc.toUtc().toIso8601String(),
      ),
      _storage.write(key: _refreshTokenKey, value: refreshToken),
      _storage.write(
        key: _refreshExpiryKey,
        value: refreshTokenExpiresAtUtc.toUtc().toIso8601String(),
      ),
    ]);
  }

  Future<String?> getAccessToken() => _storage.read(key: _accessTokenKey);

  Future<String?> getRefreshToken() => _storage.read(key: _refreshTokenKey);

  Future<DateTime?> getAccessTokenExpiry() async {
    final raw = await _storage.read(key: _accessExpiryKey);
    return raw == null ? null : DateTime.tryParse(raw)?.toUtc();
  }

  Future<DateTime?> getRefreshTokenExpiry() async {
    final raw = await _storage.read(key: _refreshExpiryKey);
    return raw == null ? null : DateTime.tryParse(raw)?.toUtc();
  }

  Future<StoredTokens?> getTokens() async {
    final results = await Future.wait([
      _storage.read(key: _accessTokenKey),
      _storage.read(key: _accessExpiryKey),
      _storage.read(key: _refreshTokenKey),
      _storage.read(key: _refreshExpiryKey),
    ]);

    final accessToken = results[0];
    final accessExpiryRaw = results[1];
    final refreshToken = results[2];
    final refreshExpiryRaw = results[3];

    if (accessToken == null ||
        accessToken.isEmpty ||
        refreshToken == null ||
        refreshToken.isEmpty) {
      return null;
    }

    final accessExpiry = accessExpiryRaw == null
        ? null
        : DateTime.tryParse(accessExpiryRaw)?.toUtc();
    final refreshExpiry = refreshExpiryRaw == null
        ? null
        : DateTime.tryParse(refreshExpiryRaw)?.toUtc();

    if (accessExpiry == null || refreshExpiry == null) {
      return null;
    }

    return StoredTokens(
      accessToken: accessToken,
      accessTokenExpiresAtUtc: accessExpiry,
      refreshToken: refreshToken,
      refreshTokenExpiresAtUtc: refreshExpiry,
    );
  }

  Future<bool> hasValidRefreshToken() async {
    final tokens = await getTokens();
    return tokens != null && !tokens.isRefreshTokenExpired;
  }

  Future<void> clear() async {
    await Future.wait([
      _storage.delete(key: _accessTokenKey),
      _storage.delete(key: _accessExpiryKey),
      _storage.delete(key: _refreshTokenKey),
      _storage.delete(key: _refreshExpiryKey),
    ]);
  }
}
