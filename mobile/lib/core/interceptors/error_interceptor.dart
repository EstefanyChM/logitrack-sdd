import 'package:dio/dio.dart';

import '../error/api_failure.dart';

class ErrorInterceptor extends Interceptor {
  @override
  void onError(DioException err, ErrorInterceptorHandler handler) {
    final failure = _convert(err);
    handler.reject(
      DioException(
        requestOptions: err.requestOptions,
        response: err.response,
        type: err.type,
        error: failure,
        message: failure.message,
      ),
    );
  }

  ApiFailure _convert(DioException error) {
    final response = error.response;
    if (response != null) {
      final data = response.data;
      if (data is Map) {
        final detail = _readString(data, 'detail');
        final title = _readString(data, 'title');
        final code = _readString(data, 'code');
        final validationErrors = _readValidationErrors(data['errors']);

        return ApiFailure(
          message: detail ?? title ?? 'Error HTTP ${response.statusCode ?? ''}',
          statusCode: response.statusCode,
          code: code,
          title: title,
          detail: detail,
          validationErrors: validationErrors,
        );
      }

      return ApiFailure(
        message: 'Error HTTP ${response.statusCode ?? ''}',
        statusCode: response.statusCode,
      );
    }

    switch (error.type) {
      case DioExceptionType.connectionTimeout:
      case DioExceptionType.sendTimeout:
      case DioExceptionType.receiveTimeout:
        return ApiFailure(
          message: 'La solicitud excedió el tiempo de espera',
        );
      case DioExceptionType.connectionError:
        return const ApiFailure(
          message: 'No fue posible conectar con el servidor',
        );
      case DioExceptionType.badCertificate:
        return const ApiFailure(
          message: 'La conexión presentó un certificado no válido',
        );
      case DioExceptionType.cancel:
        return const ApiFailure(
          message: 'La solicitud fue cancelada',
        );
      default:
        return const ApiFailure(
          message: 'Ocurrió un error inesperado',
        );
    }
  }

  static String? _readString(Map<dynamic, dynamic> data, String key) {
    final value = data[key];
    return value is String ? value : null;
  }

  static Map<String, List<String>> _readValidationErrors(Object? value) {
    if (value is! Map) {
      return const <String, List<String>>{};
    }

    final result = <String, List<String>>{};
    for (final entry in value.entries) {
      if (entry.key is! String) {
        continue;
      }

      final key = entry.key as String;
      if (entry.value is List) {
        result[key] = (entry.value as List)
            .whereType<String>()
            .toList(growable: false);
      } else if (entry.value is String) {
        result[key] = <String>[entry.value as String];
      }
    }
    return result;
  }
}
