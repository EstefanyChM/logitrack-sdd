import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/storage/secure_storage_adapter.dart';
import 'package:logitrack_mobile/core/storage/token_storage.dart';

class MemorySecureStorageAdapter implements SecureStorageAdapter {
  final Map<String, String> values = <String, String>{};

  @override
  Future<void> write({required String key, required String value}) async {
    values[key] = value;
  }

  @override
  Future<String?> read({required String key}) async => values[key];

  @override
  Future<void> delete({required String key}) async {
    values.remove(key);
  }
}

class MemoryTokenStorage implements TokenStorage {
  String? token;

  @override
  Future<void> saveToken(String token) async {
    this.token = token;
  }

  @override
  Future<String?> readToken() async => token;

  @override
  Future<void> deleteToken() async {
    token = null;
  }
}

void main() {
  group('TokenStorage', () {
    test('guarda y lee un token', () async {
      final storage = MemoryTokenStorage();

      await storage.saveToken('test-token');

      expect(await storage.readToken(), 'test-token');
    });

    test('elimina el token', () async {
      final storage = MemoryTokenStorage();
      await storage.saveToken('test-token');

      await storage.deleteToken();

      expect(await storage.readToken(), isNull);
    });

    test('devuelve ausencia cuando no hay token', () async {
      final storage = MemoryTokenStorage();

      expect(await storage.readToken(), isNull);
    });

    test('puede sustituirse mediante ProviderContainer', () async {
      final storage = MemoryTokenStorage();
      final container = ProviderContainer(
        overrides: [
          tokenStorageProvider.overrideWithValue(storage),
        ],
      );
      addTearDown(container.dispose);

      await container.read(tokenStorageProvider).saveToken('overridden-token');

      expect(await container.read(tokenStorageProvider).readToken(), 'overridden-token');
    });
  });
  group('SecureTokenStorage', () {
    test('guarda y lee el token sin almacenamiento real', () async {
      final adapter = MemorySecureStorageAdapter();
      final storage = SecureTokenStorage(storage: adapter);

      await storage.saveToken('secure-token');

      expect(await storage.readToken(), 'secure-token');
    });

    test('elimina el token sin almacenamiento real', () async {
      final adapter = MemorySecureStorageAdapter();
      final storage = SecureTokenStorage(storage: adapter);
      await storage.saveToken('secure-token');

      await storage.deleteToken();

      expect(await storage.readToken(), isNull);
    });

    test('lee ausencia cuando no existe token', () async {
      final adapter = MemorySecureStorageAdapter();
      final storage = SecureTokenStorage(storage: adapter);

      expect(await storage.readToken(), isNull);
    });
  });
  group('SecureStorageAdapter', () {
    test('guarda y lee un valor', () async {
      final storage = MemorySecureStorageAdapter();

      await storage.write(key: 'test-key', value: 'test-value');

      expect(await storage.read(key: 'test-key'), 'test-value');
    });

    test('elimina un valor', () async {
      final storage = MemorySecureStorageAdapter();
      await storage.write(key: 'test-key', value: 'test-value');

      await storage.delete(key: 'test-key');

      expect(await storage.read(key: 'test-key'), isNull);
    });

    test('devuelve ausencia cuando no hay valor', () async {
      final storage = MemorySecureStorageAdapter();

      expect(await storage.read(key: 'non-existing-key'), isNull);
    });
  });
}
