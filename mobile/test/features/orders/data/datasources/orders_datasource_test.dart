import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/error/result.dart';
import 'package:logitrack_mobile/core/interceptors/error_interceptor.dart';
import 'package:logitrack_mobile/features/orders/data/datasources/orders_datasource.dart';
import 'package:logitrack_mobile/features/orders/data/models/order_model.dart';
import 'package:logitrack_mobile/features/orders/domain/entities/order.dart';

class RecordingHttpClientAdapter implements HttpClientAdapter {
  RecordingHttpClientAdapter({
    this.statusCode = 200,
    this.responseData,
  });

  final int statusCode;
  final Object? responseData;
  RequestOptions? capturedOptions;
  Object? capturedData;

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    capturedOptions = options;
    capturedData = options.data;

    if (statusCode >= 400) {
      throw DioException(
        requestOptions: options,
        response: Response<dynamic>(
          requestOptions: options,
          statusCode: statusCode,
          data: responseData,
        ),
        type: DioExceptionType.badResponse,
      );
    }

    final encoded = jsonEncode(responseData);
    return ResponseBody.fromString(
      encoded,
      statusCode,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}

Dio createTestDio(RecordingHttpClientAdapter adapter) {
  final dio = Dio(BaseOptions(baseUrl: 'http://test.local'));
  dio.interceptors.add(ErrorInterceptor());
  dio.httpClientAdapter = adapter;
  return dio;
}

Map<String, dynamic> orderJson({
  String status = 'Assigned',
  String? driverId = 'driver-id',
}) {
  return <String, dynamic>{
    'id': 'order-id',
    'customerName': 'Juan Pérez',
    'deliveryAddress': 'Av. Larco 123',
    'totalAmount': 150.50,
    'status': status,
    'driverId': driverId,
    'createdAt': '2026-11-28T18:00:00Z',
  };
}

void main() {
  group('OrdersDatasource', () {
    test('lista pedidos y deserializa la respuesta', () async {
      final adapter = RecordingHttpClientAdapter(
        responseData: <Object>[orderJson()],
      );
      final datasource = OrdersDatasource(createTestDio(adapter));

      final result = await datasource.getDriverOrders();

      expect(result, isA<Success<List<OrderModel>>>());
      final success = result as Success<List<OrderModel>>;
      expect(success.value, hasLength(1));
      expect(success.value.first.id, 'order-id');
      expect(adapter.capturedOptions?.method, 'GET');
      expect(adapter.capturedOptions?.path, '/api/v1/orders');
    });

    test('actualiza el estado y envía método, ruta y cuerpo correctos', () async {
      final adapter = RecordingHttpClientAdapter(
        responseData: orderJson(status: 'InTransit'),
      );
      final datasource = OrdersDatasource(createTestDio(adapter));

      final result = await datasource.updateOrderStatus(
        'order-id',
        OrderStatus.inTransit,
      );

      expect(result, isA<Success<OrderModel>>());
      expect(adapter.capturedOptions?.method, 'PATCH');
      expect(adapter.capturedOptions?.path, '/api/v1/orders/order-id/status');
      expect(adapter.capturedData, <String, dynamic>{'newStatus': 'InTransit'});
    });

    for (final statusCode in <int>[400, 401, 403, 404, 409]) {
      test('convierte HTTP $statusCode a ApiFailure con status y code', () async {
        final code = switch (statusCode) {
          400 => 'validation.failed',
          401 => 'auth.unauthorized',
          403 => 'auth.forbidden',
          404 => 'order.not_found',
          _ => 'order.invalid_transition',
        };
        final adapter = RecordingHttpClientAdapter(
          statusCode: statusCode,
          responseData: <String, dynamic>{
            'title': 'Error',
            'detail': 'Detalle del error',
            'code': code,
          },
        );
        final datasource = OrdersDatasource(createTestDio(adapter));

        final result = await datasource.getDriverOrders();

        expect(result, isA<Failure<List<OrderModel>>>());
        final failure = result as Failure<List<OrderModel>>;
        expect(failure.error.statusCode, statusCode);
        expect(failure.error.code, code);
        expect(failure.error.detail, 'Detalle del error');
      });
    }

    test('conserva errores de validación por campo', () async {
      final adapter = RecordingHttpClientAdapter(
        statusCode: 400,
        responseData: <String, dynamic>{
          'title': 'Validation',
          'detail': 'Datos inválidos',
          'code': 'validation.failed',
          'errors': <String, dynamic>{
            'customerName': <String>['Obligatorio'],
          },
        },
      );
      final datasource = OrdersDatasource(createTestDio(adapter));

      final result = await datasource.updateOrderStatus(
        'order-id',
        OrderStatus.delivered,
      );

      expect(result, isA<Failure<OrderModel>>());
      final failure = result as Failure<OrderModel>;
      expect(failure.error.statusCode, 400);
      expect(failure.error.code, 'validation.failed');
      expect(failure.error.validationErrors['customerName'], <String>['Obligatorio']);
    });
  });
}
