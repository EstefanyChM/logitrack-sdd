import 'package:dio/dio.dart';

import '../../../../core/error/api_failure.dart';
import '../../../../core/error/result.dart';
import '../../domain/entities/order.dart';
import '../models/order_model.dart';

class OrdersDatasource {
  OrdersDatasource(this._dio);

  final Dio _dio;

  Future<Result<List<OrderModel>>> getDriverOrders() async {
    try {
      final response = await _dio.get<dynamic>('/api/v1/orders');
      final data = response.data;
      if (data is! List) {
        return const Failure<List<OrderModel>>(
          ApiFailure(message: 'Respuesta de pedidos inesperada'),
        );
      }

      final models = <OrderModel>[];
      for (final item in data) {
        if (item is! Map) {
          return const Failure<List<OrderModel>>(
            ApiFailure(message: 'Respuesta de pedidos inválida'),
          );
        }
        models.add(
          OrderModel.fromJson(
            item.map(
              (key, value) => MapEntry(key.toString(), value),
            ),
          ),
        );
      }
      return Success<List<OrderModel>>(List.unmodifiable(models));
    } on DioException catch (error) {
      return Failure<List<OrderModel>>(_failureFromDioError(error));
    } on FormatException catch (error) {
      return Failure<List<OrderModel>>(ApiFailure(message: error.message));
    }
  }

  Future<Result<OrderModel>> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  ) async {
    try {
      final response = await _dio.patch<dynamic>(
        '/api/v1/orders/$orderId/status',
        data: <String, dynamic>{
          'newStatus': _statusJson(newStatus),
        },
      );
      final data = response.data;
      if (data is! Map) {
        return const Failure<OrderModel>(
          ApiFailure(message: 'Respuesta de pedido inesperada'),
        );
      }

      final model = OrderModel.fromJson(
        data.map(
          (key, value) => MapEntry(key.toString(), value),
        ),
      );
      return Success<OrderModel>(model);
    } on DioException catch (error) {
      return Failure<OrderModel>(_failureFromDioError(error));
    } on FormatException catch (error) {
      return Failure<OrderModel>(ApiFailure(message: error.message));
    }
  }

  static String _statusJson(OrderStatus status) {
    return switch (status) {
      OrderStatus.pending => 'Pending',
      OrderStatus.assigned => 'Assigned',
      OrderStatus.inTransit => 'InTransit',
      OrderStatus.delivered => 'Delivered',
    };
  }

  ApiFailure _failureFromDioError(DioException error) {
    final attached = error.error;
    if (attached is ApiFailure) {
      return attached;
    }

    final response = error.response;
    if (response != null) {
      final data = response.data;
      if (data is Map) {
        final code = _stringValue(data['code']);
        final title = _stringValue(data['title']);
        final detail = _stringValue(data['detail']);
        final validationErrors = _validationErrors(data['errors']);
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

    return switch (error.type) {
      DioExceptionType.connectionTimeout ||
      DioExceptionType.sendTimeout ||
      DioExceptionType.receiveTimeout => const ApiFailure(
          message: 'La solicitud excedió el tiempo de espera',
        ),
      DioExceptionType.connectionError => const ApiFailure(
          message: 'No fue posible conectar con el servidor',
        ),
      _ => const ApiFailure(message: 'Ocurrió un error inesperado'),
    };
  }

  static String? _stringValue(Object? value) {
    return value is String ? value : null;
  }

  static Map<String, List<String>> _validationErrors(Object? value) {
    if (value is! Map) {
      return const <String, List<String>>{};
    }

    final result = <String, List<String>>{};
    for (final entry in value.entries) {
      if (entry.key is! String) {
        continue;
      }
      if (entry.value is List) {
        result[entry.key as String] = (entry.value as List)
            .whereType<String>()
            .toList(growable: false);
      } else if (entry.value is String) {
        result[entry.key as String] = <String>[entry.value as String];
      }
    }
    return result;
  }
}
