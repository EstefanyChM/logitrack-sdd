import '../../../../core/error/result.dart';

import '../../domain/entities/order.dart';
import '../../domain/repositories/orders_repository.dart';
import '../datasources/orders_datasource.dart';

class OrdersRepositoryImpl implements OrdersRepository {
  const OrdersRepositoryImpl(this._datasource);

  final OrdersDatasource _datasource;

  @override
  Future<Result<List<OrderEntity>>> getDriverOrders() async {
    final result = await _datasource.getDriverOrders();

    return switch (result) {
      Success(:final value) => Success<List<OrderEntity>>(
          value.map((model) => model.toEntity()).toList(growable: false),
        ),
      Failure(:final error) => Failure<List<OrderEntity>>(error),
    };
  }

  @override
  Future<Result<OrderEntity>> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  ) async {
    final result = await _datasource.updateOrderStatus(orderId, newStatus);

    return switch (result) {
      Success(:final value) => Success<OrderEntity>(value.toEntity()),
      Failure(:final error) => Failure<OrderEntity>(error),
    };
  }
}
