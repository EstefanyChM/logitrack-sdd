import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/storage/token_storage.dart';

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
}
