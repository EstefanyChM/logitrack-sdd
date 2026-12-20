import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/error/result.dart';
import 'package:logitrack_mobile/features/orders/domain/entities/order.dart';
import 'package:logitrack_mobile/features/orders/domain/repositories/orders_repository.dart';
import 'package:logitrack_mobile/features/orders/domain/usecases/get_driver_orders.dart';
import 'package:logitrack_mobile/features/orders/domain/usecases/update_order_status.dart';

class FakeOrdersRepository implements OrdersRepository {
  Result<List<OrderEntity>> getResult = const Success<List<OrderEntity>>(<OrderEntity>[]);
  Result<OrderEntity>? updateResult;
  String? updatedOrderId;
  OrderStatus? updatedStatus;

  @override
  Future<Result<List<OrderEntity>>> getDriverOrders() async => getResult;

  @override
  Future<Result<OrderEntity>> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  ) async {
    updatedOrderId = orderId;
    updatedStatus = newStatus;
    return updateResult!;
  }
}

void main() {
  test('GetDriverOrders delega al repositorio', () async {
    final repository = FakeOrdersRepository();
    final useCase = GetDriverOrders(repository);

    final result = await useCase();

    expect(result, isA<Success<List<OrderEntity>>>());
  });

  test('UpdateOrderStatus delega el pedido y estado sin calcular transición', () async {
    final repository = FakeOrdersRepository();
    final order = OrderEntity(
      id: 'order-id',
      customerName: 'Cliente',
      deliveryAddress: 'Dirección',
      totalAmount: 10,
      status: OrderStatus.inTransit,
      driverId: 'driver-id',
      createdAt: DateTime.utc(2023, 1, 1),
    );
    repository.updateResult = Success<OrderEntity>(order);
    final useCase = UpdateOrderStatus(repository);

    final result = await useCase('order-id', OrderStatus.delivered);

    expect(result, isA<Success<OrderEntity>>());
    expect(repository.updatedOrderId, 'order-id');
    expect(repository.updatedStatus, OrderStatus.delivered);
  });
}
