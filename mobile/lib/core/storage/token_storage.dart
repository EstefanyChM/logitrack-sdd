import 'package:flutter_riverpod/flutter_riverpod.dart';

import 'secure_storage_adapter.dart';

abstract class TokenStorage {
  Future<void> saveToken(String token);

  Future<String?> readToken();

  Future<void> deleteToken();
}

class SecureTokenStorage implements TokenStorage {
  SecureTokenStorage({SecureStorageAdapter? storage})
      : _storage = storage ?? FlutterSecureStorageAdapter();

  final SecureStorageAdapter _storage;
  static const _tokenKey = 'auth_token';

  @override
  Future<void> saveToken(String token) {
    return _storage.write(key: _tokenKey, value: token);
  }

  @override
  Future<String?> readToken() {
    return _storage.read(key: _tokenKey);
  }

  @override
  Future<void> deleteToken() {
    return _storage.delete(key: _tokenKey);
  }
}

final tokenStorageProvider = Provider<TokenStorage>((ref) {
  return SecureTokenStorage();
});
