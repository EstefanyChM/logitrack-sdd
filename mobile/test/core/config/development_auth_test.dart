import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/config/app_config.dart';
import 'package:logitrack_mobile/core/config/development_auth.dart';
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
  test('en desarrollo un DEV_JWT no vacío inicializa el token', () async {
    final storage = MemoryTokenStorage();
    final config = AppConfig(
      baseUrl: 'http://localhost:5239',
      devJwt: 'development-token',
      isDevelopment: true,
    );

    await initializeDevelopmentAuth(config, storage);

    expect(await storage.readToken(), 'development-token');
  });

  test('en desarrollo DEV_JWT vacío no genera autenticación', () async {
    final storage = MemoryTokenStorage();
    final config = AppConfig(
      baseUrl: 'http://localhost:5239',
      devJwt: '',
      isDevelopment: true,
    );

    await initializeDevelopmentAuth(config, storage);

    expect(await storage.readToken(), isNull);
  });

  test('en producción DEV_JWT no puede habilitar autenticación', () async {
    final storage = MemoryTokenStorage();
    final config = AppConfig(
      baseUrl: 'http://localhost:5239',
      devJwt: 'must-not-be-used',
      isDevelopment: false,
    );

    await initializeDevelopmentAuth(config, storage);

    expect(await storage.readToken(), isNull);
  });

  test('DEV_JWT no reemplaza un token seguro existente', () async {
    final storage = MemoryTokenStorage()..token = 'existing-token';
    final config = AppConfig(
      baseUrl: 'http://localhost:5239',
      devJwt: 'development-token',
      isDevelopment: true,
    );

    await initializeDevelopmentAuth(config, storage);

    expect(await storage.readToken(), 'existing-token');
  });
}
