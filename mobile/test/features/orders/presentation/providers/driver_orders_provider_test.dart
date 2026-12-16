import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/error/api_failure.dart';
import 'package:logitrack_mobile/core/error/result.dart';
import 'package:logitrack_mobile/features/orders/data/orders_providers.dart';
import 'package:logitrack_mobile/features/orders/domain/entities/order.dart';
import 'package:logitrack_mobile/features/orders/domain/repositories/orders_repository.dart';
import 'package:logitrack_mobile/features/orders/domain/usecases/get_driver_orders.dart';
import 'package:logitrack_mobile/features/orders/presentation/providers/driver_orders_provider.dart';

class PendingOrdersRepository implements OrdersRepository {
  final Completer<Result<List<OrderEntity>>> ordersCompleter =
      Completer<Result<List<OrderEntity>>>();

  @override
  Future<Result<List<OrderEntity>>> getDriverOrders() {
    return ordersCompleter.future;
  }

  @override
  Future<Result<OrderEntity>> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  ) {
    throw UnimplementedError();
  }
}

OrderEntity testOrder() {
  return OrderEntity(
    id: 'order-id',
    customerName: 'Cliente',
    deliveryAddress: 'Dirección',
    totalAmount: 10,
    status: OrderStatus.assigned,
    driverId: 'driver-id',
    createdAt: DateTime.utc(2026, 11, 28),
  );
}

void main() {
  group('DriverOrdersNotifier', () {
    test('exhibe AsyncLoading mientras la carga está pendiente', () {
      final repository = PendingOrdersRepository();
      final useCase = GetDriverOrders(repository);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(useCase),
        ],
      );
      addTearDown(container.dispose);

      container.listen(driverOrdersProvider, (previous, next) {});

      expect(container.read(driverOrdersProvider), isA<AsyncLoading<List<OrderEntity>>>());
    });

    test('publica una lista de pedidos con AsyncData tras Success', () async {
      final repository = PendingOrdersRepository();
      final useCase = GetDriverOrders(repository);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(useCase),
        ],
      );
      addTearDown(container.dispose);

      container.listen(driverOrdersProvider, (previous, next) {});
      final order = testOrder();
      repository.ordersCompleter.complete(
        Success<List<OrderEntity>>(<OrderEntity>[order]),
      );

      final result = await container.read(driverOrdersProvider.future);

      expect(result, <OrderEntity>[order]);
      expect(container.read(driverOrdersProvider), isA<AsyncData<List<OrderEntity>>>());
    });

    test('publica AsyncData con lista vacía tras Success vacío', () async {
      final repository = PendingOrdersRepository();
      final useCase = GetDriverOrders(repository);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(useCase),
        ],
      );
      addTearDown(container.dispose);

      container.listen(driverOrdersProvider, (previous, next) {});
      repository.ordersCompleter.complete(
        const Success<List<OrderEntity>>(<OrderEntity>[]),
      );

      final result = await container.read(driverOrdersProvider.future);

      expect(result, isEmpty);
      expect(container.read(driverOrdersProvider), isA<AsyncData<List<OrderEntity>>>());
    });

    test('publica AsyncError y conserva el ApiFailure original', () async {
      const error = ApiFailure(
        message: 'No fue posible cargar los pedidos',
        statusCode: 500,
        code: 'orders.load_failed',
      );
      final repository = PendingOrdersRepository();
      final useCase = GetDriverOrders(repository);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(useCase),
        ],
      );
      addTearDown(container.dispose);

      final errorState = Completer<AsyncValue<List<OrderEntity>>>();
      container.listen<AsyncValue<List<OrderEntity>>>(
        driverOrdersProvider,
        (previous, next) {
          if (!errorState.isCompleted && next is AsyncError<List<OrderEntity>>) {
            errorState.complete(next);
          }
        },
      );
      repository.ordersCompleter.complete(
        const Failure<List<OrderEntity>>(error),
      );

      final state = await errorState.future;
      expect(state, isA<AsyncError<List<OrderEntity>>>());
      expect(state.error, same(error));
    });
  });
}
