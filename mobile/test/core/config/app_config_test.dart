import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/config/app_config.dart';

void main() {
  group('AppConfig', () {
    test('lee correctamente la URL configurada', () {
      final config = AppConfig(baseUrl: 'http://localhost:5239');

      expect(config.baseUrl, 'http://localhost:5239');
    });

    test('rechaza una URL vacía', () {
      expect(
        () => AppConfig(baseUrl: ''),
        throwsStateError,
      );
    });

    test('rechaza una URL inválida', () {
      expect(
        () => AppConfig(baseUrl: '://not-a-valid-url'),
        throwsStateError,
      );
    });

    test('rechaza esquemas distintos de HTTP o HTTPS', () {
      expect(
        () => AppConfig(baseUrl: 'ftp://localhost:5239'),
        throwsStateError,
      );
    });

    test('rechaza una URL sin host', () {
      expect(
        () => AppConfig(baseUrl: 'http:///api'),
        throwsStateError,
      );
    });
  });
}
