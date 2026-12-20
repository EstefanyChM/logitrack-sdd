import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

class AppConfig {
  AppConfig({
    required String baseUrl,
    String devJwt = '',
    bool? isDevelopment,
  })  : baseUrl = _validateBaseUrl(baseUrl),
        devJwt = devJwt.trim(),
        isDevelopment = isDevelopment ?? kDebugMode;

  factory AppConfig.fromEnvironment() {
    final developmentJwt = kDebugMode
        ? const String.fromEnvironment('DEV_JWT')
        : '';

    return AppConfig(
      baseUrl: const String.fromEnvironment('API_BASE_URL'),
      devJwt: developmentJwt,
      isDevelopment: kDebugMode,
    );
  }

  final String baseUrl;
  final String devJwt;
  final bool isDevelopment;

  static String _validateBaseUrl(String value) {
    if (value.trim().isEmpty) {
      throw StateError('API_BASE_URL no está configurada');
    }

    final trimmed = value.trim();
    final uri = Uri.tryParse(trimmed);
    if (uri == null) {
      throw StateError('API_BASE_URL no es una URL válida');
    }

    final scheme = uri.scheme.toLowerCase();
    if (scheme != 'http' && scheme != 'https') {
      throw StateError(
        'API_BASE_URL debe usar el esquema HTTP o HTTPS',
      );
    }

    if (uri.host.isEmpty) {
      throw StateError('API_BASE_URL debe incluir un host');
    }

    if (uri.userInfo.isNotEmpty || uri.query.isNotEmpty || uri.fragment.isNotEmpty) {
      throw StateError(
        'API_BASE_URL debe representar únicamente el origen raíz del backend',
      );
    }

    if (uri.path.isNotEmpty && uri.path != '/') {
      throw StateError(
        'API_BASE_URL no debe incluir /api/v1 ni otra ruta',
      );
    }

    return trimmed;
  }
}

final appConfigProvider = Provider<AppConfig>((ref) {
  return AppConfig.fromEnvironment();
});
