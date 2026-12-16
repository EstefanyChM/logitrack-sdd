import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/config/app_config.dart';
import 'package:logitrack_mobile/core/network/dio_provider.dart';

void main() {
  group('dioProvider', () {
    test('proporciona una instancia de Dio', () {
      final container = ProviderContainer(
        overrides: [
          appConfigProvider.overrideWithValue(
            AppConfig(baseUrl: 'http://localhost:5239'),
          ),
        ],
      );
      addTearDown(container.dispose);

      final dio = container.read(dioProvider);

      expect(dio, isA<Dio>());
    });

    test('usa el origen configurado en AppConfig como baseUrl', () {
      final container = ProviderContainer(
        overrides: [
          appConfigProvider.overrideWithValue(
            AppConfig(baseUrl: 'https://api.example.com'),
          ),
        ],
      );
      addTearDown(container.dispose);

      final dio = container.read(dioProvider);

      expect(dio.options.baseUrl, 'https://api.example.com');
    });

    test('permite sustituir AppConfig mediante overrides', () {
      final container = ProviderContainer(
        overrides: [
          appConfigProvider.overrideWithValue(
            AppConfig(baseUrl: 'http://test.example.com'),
          ),
        ],
      );
      addTearDown(container.dispose);

      expect(
        container.read(appConfigProvider).baseUrl,
        'http://test.example.com',
      );
      expect(
        container.read(dioProvider).options.baseUrl,
        'http://test.example.com',
      );
    });

    test('no crea instancias adicionales ni usa estado global', () {
      final container = ProviderContainer(
        overrides: [
          appConfigProvider.overrideWithValue(
            AppConfig(baseUrl: 'http://localhost:5239'),
          ),
        ],
      );
      addTearDown(container.dispose);

      final first = container.read(dioProvider);
      final second = container.read(dioProvider);

      expect(identical(first, second), isTrue);
    });
  });
}
