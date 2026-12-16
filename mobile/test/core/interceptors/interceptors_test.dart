import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/error/api_failure.dart';
import 'package:logitrack_mobile/core/interceptors/auth_interceptor.dart';
import 'package:logitrack_mobile/core/interceptors/error_interceptor.dart';
import 'package:logitrack_mobile/core/storage/token_storage.dart';

class MemoryTokenStorage implements TokenStorage {
  MemoryTokenStorage(this.token);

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

class FakeHttpClientAdapter implements HttpClientAdapter {
  FakeHttpClientAdapter({this.response, this.dioException});

  final Response<dynamic>? response;
  final DioException? dioException;
  RequestOptions? capturedOptions;

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    capturedOptions = options;
    if (dioException != null) {
      throw dioException!;
    }

    final result = response ?? Response<dynamic>(
      requestOptions: options,
      statusCode: 200,
      data: const <String, dynamic>{},
    );
    return ResponseBody.fromString(
      '',
      result.statusCode ?? 200,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}

Dio createDio(MemoryTokenStorage storage) {
  final dio = Dio(BaseOptions(baseUrl: 'http://test.local'));
  dio.interceptors.add(AuthInterceptor(storage));
  dio.interceptors.add(ErrorInterceptor());
  return dio;
}

void main() {
  group('AuthInterceptor', () {
    test('sin token no agrega Authorization', () async {
      final adapter = FakeHttpClientAdapter();
      final dio = createDio(MemoryTokenStorage(null));
      dio.httpClientAdapter = adapter;

      await dio.get('/orders');

      expect(adapter.capturedOptions?.headers.containsKey('Authorization'), isFalse);
    });

    test('con token agrega Bearer', () async {
      final adapter = FakeHttpClientAdapter();
      final dio = createDio(MemoryTokenStorage('secret-token'));
      dio.httpClientAdapter = adapter;

      await dio.get('/orders');

      expect(
        adapter.capturedOptions?.headers['Authorization'],
        'Bearer secret-token',
      );
    });

    test('no sobrescribe Authorization existente', () async {
      final adapter = FakeHttpClientAdapter();
      final dio = createDio(MemoryTokenStorage('secret-token'));
      dio.httpClientAdapter = adapter;

      await dio.get(
        '/orders',
        options: Options(headers: {'Authorization': 'Custom existing'}),
      );

      expect(
        adapter.capturedOptions?.headers['Authorization'],
        'Custom existing',
      );
    });
  });

  group('ErrorInterceptor', () {
    test('ProblemDetails conserva status, code y detail', () async {
      final dio = createDio(MemoryTokenStorage(null));
      final adapter = FakeHttpClientAdapter();
      dio.httpClientAdapter = adapter;

      adapter.dioException;
      final requestOptions = RequestOptions(path: '/orders');
      final dioException = DioException(
        requestOptions: requestOptions,
        response: Response<dynamic>(
          requestOptions: requestOptions,
          statusCode: 409,
          data: <String, dynamic>{
            'title': 'Conflict',
            'detail': 'El estado no puede avanzar',
            'code': 'order.invalid_transition',
          },
        ),
        type: DioExceptionType.badResponse,
      );
      adapter.dioException;

      final failingAdapter = FakeHttpClientAdapter(dioException: dioException);
      dio.httpClientAdapter = failingAdapter;

      try {
        await dio.get('/orders');
        fail('Se esperaba DioException');
      } on DioException catch (error) {
        final failure = error.error;
        expect(failure, isA<ApiFailure>());
        final apiFailure = failure as ApiFailure;
        expect(apiFailure.statusCode, 409);
        expect(apiFailure.code, 'order.invalid_transition');
        expect(apiFailure.detail, 'El estado no puede avanzar');
      }
    });

    test('conserva errores de validación por campo', () async {
      final dio = createDio(MemoryTokenStorage(null));
      final requestOptions = RequestOptions(path: '/orders');
      dio.httpClientAdapter = FakeHttpClientAdapter(
        dioException: DioException(
          requestOptions: requestOptions,
          response: Response<dynamic>(
            requestOptions: requestOptions,
            statusCode: 400,
            data: <String, dynamic>{
              'title': 'Validation',
              'detail': 'Datos inválidos',
              'code': 'validation.failed',
              'errors': <String, dynamic>{
                'customerName': <String>['Obligatorio'],
                'totalAmount': 'Debe ser mayor que cero',
              },
            },
          ),
          type: DioExceptionType.badResponse,
        ),
      );

      try {
        await dio.get('/orders');
        fail('Se esperaba DioException');
      } on DioException catch (error) {
        final apiFailure = error.error as ApiFailure;
        expect(apiFailure.statusCode, 400);
        expect(apiFailure.validationErrors['customerName'], <String>['Obligatorio']);
        expect(apiFailure.validationErrors['totalAmount'], <String>['Debe ser mayor que cero']);
      }
    });

    test('error de conexión produce ApiFailure apropiado', () async {
      final dio = createDio(MemoryTokenStorage(null));
      final requestOptions = RequestOptions(path: '/orders');
      dio.httpClientAdapter = FakeHttpClientAdapter(
        dioException: DioException(
          requestOptions: requestOptions,
          type: DioExceptionType.connectionError,
        ),
      );

      try {
        await dio.get('/orders');
        fail('Se esperaba DioException');
      } on DioException catch (error) {
        final apiFailure = error.error as ApiFailure;
        expect(apiFailure.message, 'No fue posible conectar con el servidor');
        expect(apiFailure.statusCode, isNull);
      }
    });

    test('error inesperado produce ApiFailure apropiado', () async {
      final dio = createDio(MemoryTokenStorage(null));
      final requestOptions = RequestOptions(path: '/orders');
      dio.httpClientAdapter = FakeHttpClientAdapter(
        dioException: DioException(
          requestOptions: requestOptions,
          type: DioExceptionType.unknown,
        ),
      );

      try {
        await dio.get('/orders');
        fail('Se esperaba DioException');
      } on DioException catch (error) {
        final apiFailure = error.error as ApiFailure;
        expect(apiFailure.message, 'Ocurrió un error inesperado');
      }
    });
  });
}
