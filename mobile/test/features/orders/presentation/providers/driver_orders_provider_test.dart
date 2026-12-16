import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/error/api_failure.dart';
import 'package:logitrack_mobile/core/error/result.dart';
import 'package:logitrack_mobile/features/orders/data/orders_providers.dart';
import 'package:logitrack_mobile/features/orders/domain/entities/order.dart';
import 'package:logitrack_mobile/features/orders/domain/repositories/orders_repository.dart';
import 'package:logitrack_mobile/features/orders/domain/usecases/get_driver_orders.dart';
import 'package:logitrack_mobile/features/orders/domain/usecases/update_order_status.dart';
import 'package:logitrack_mobile/features/orders/presentation/providers/driver_orders_provider.dart';

class ControllableOrdersRepository implements OrdersRepository {
  ControllableOrdersRepository({required this.initialOrders});

  final List<OrderEntity> initialOrders;
  Result<List<OrderEntity>>? reloadResult;
  Result<OrderEntity>? updateResult;
  int getCalls = 0;
  int updateCalls = 0;
  String? updatedOrderId;
  OrderStatus? updatedStatus;

  @override
  Future<Result<List<OrderEntity>>> getDriverOrders() async {
    getCalls++;
    if (reloadResult != null && getCalls > 1) {
      return reloadResult!;
    }
    return Success<List<OrderEntity>>(initialOrders);
  }

  @override
  Future<Result<OrderEntity>> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  ) async {
    updateCalls++;
    updatedOrderId = orderId;
    updatedStatus = newStatus;
    if (updateResult != null) {
      return updateResult!;
    }
    return Success<OrderEntity>(
      OrderEntity(
        id: orderId,
        customerName: 'Cliente',
        deliveryAddress: 'Dirección',
        totalAmount: 10,
        status: newStatus,
        driverId: 'driver-id',
        createdAt: DateTime.utc(2026, 11, 28),
      ),
    );
  }
}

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

    test('actualización exitosa inicia entrega con InTransit', () async {
      final initial = testOrder();
      final repository = ControllableOrdersRepository(initialOrders: <OrderEntity>[initial]);
      repository.updateResult = Success<OrderEntity>(
        OrderEntity(
          id: initial.id,
          customerName: initial.customerName,
          deliveryAddress: initial.deliveryAddress,
          totalAmount: initial.totalAmount,
          status: OrderStatus.inTransit,
          driverId: initial.driverId,
          createdAt: initial.createdAt,
        ),
      );
      final container = ProviderContainer(overrides: [
        getDriverOrdersProvider.overrideWithValue(GetDriverOrders(repository)),
        updateOrderStatusProvider.overrideWithValue(UpdateOrderStatus(repository)),
      ]);
      addTearDown(container.dispose);

      await container.read(driverOrdersProvider.future);
      await container.read(driverOrdersProvider.notifier).updateOrderStatus(initial.id, OrderStatus.inTransit);

      expect(repository.updatedOrderId, initial.id);
      expect(repository.updatedStatus, OrderStatus.inTransit);
      expect(container.read(driverOrdersProvider).value!.single.status, OrderStatus.inTransit);
      expect(initial.status, OrderStatus.assigned);
    });

    test('actualización exitosa confirma entrega con Delivered', () async {
      final initial = testOrder();
      final inTransit = OrderEntity(
        id: initial.id,
        customerName: initial.customerName,
        deliveryAddress: initial.deliveryAddress,
        totalAmount: initial.totalAmount,
        status: OrderStatus.inTransit,
        driverId: initial.driverId,
        createdAt: initial.createdAt,
      );
      final repository = ControllableOrdersRepository(
        initialOrders: <OrderEntity>[inTransit],
      );
      repository.updateResult = Success<OrderEntity>(
        OrderEntity(
          id: inTransit.id,
          customerName: inTransit.customerName,
          deliveryAddress: inTransit.deliveryAddress,
          totalAmount: inTransit.totalAmount,
          status: OrderStatus.delivered,
          driverId: inTransit.driverId,
          createdAt: inTransit.createdAt,
        ),
      );
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(GetDriverOrders(repository)),
          updateOrderStatusProvider.overrideWithValue(UpdateOrderStatus(repository)),
        ],
      );
      addTearDown(container.dispose);

      await container.read(driverOrdersProvider.future);
      await container.read(driverOrdersProvider.notifier).updateOrderStatus(
        inTransit.id,
        OrderStatus.delivered,
      );

      expect(repository.updatedOrderId, inTransit.id);
      expect(repository.updatedStatus, OrderStatus.delivered);
      expect(
        container.read(driverOrdersProvider).value!.single.status,
        OrderStatus.delivered,
      );
    });

    test('409 recarga la lista y no realiza otro PATCH', () async {
      final initial = testOrder();
      const conflict = ApiFailure(message: 'El pedido cambió simultáneamente', statusCode: 409, code: 'order.concurrency_conflict');
      final repository = ControllableOrdersRepository(initialOrders: <OrderEntity>[initial])
        ..updateResult = const Failure<OrderEntity>(conflict)
        ..reloadResult = Success<List<OrderEntity>>(<OrderEntity>[OrderEntity(id: initial.id, customerName: initial.customerName, deliveryAddress: initial.deliveryAddress, totalAmount: initial.totalAmount, status: OrderStatus.delivered, driverId: initial.driverId, createdAt: initial.createdAt)]);
      final container = ProviderContainer(overrides: [
        getDriverOrdersProvider.overrideWithValue(GetDriverOrders(repository)),
        updateOrderStatusProvider.overrideWithValue(UpdateOrderStatus(repository)),
      ]);
      addTearDown(container.dispose);

      await container.read(driverOrdersProvider.future);
      await container.read(driverOrdersProvider.notifier).updateOrderStatus(initial.id, OrderStatus.inTransit);

      expect(repository.updateCalls, 1);
      expect(repository.getCalls, 2);
      expect(container.read(driverOrdersProvider).value!.single.status, OrderStatus.delivered);
      expect(container.read(driverOrdersProvider.notifier).updateFailure, same(conflict));
    });

    test('errores distintos de 409 no recargan', () async {
      final initial = testOrder();
      const failure = ApiFailure(message: 'Pedido no encontrado', statusCode: 404, code: 'order.not_found');
      final repository = ControllableOrdersRepository(initialOrders: <OrderEntity>[initial])
        ..updateResult = const Failure<OrderEntity>(failure);
      final container = ProviderContainer(overrides: [
        getDriverOrdersProvider.overrideWithValue(GetDriverOrders(repository)),
        updateOrderStatusProvider.overrideWithValue(UpdateOrderStatus(repository)),
      ]);
      addTearDown(container.dispose);

      await container.read(driverOrdersProvider.future);
      await container.read(driverOrdersProvider.notifier).updateOrderStatus(initial.id, OrderStatus.inTransit);

      expect(repository.updateCalls, 1);
      expect(repository.getCalls, 1);
      expect(container.read(driverOrdersProvider.notifier).updateFailure, same(failure));
    });

    test('fallo de recarga conserva conflicto y error de recarga', () async {
      final initial = testOrder();
      const conflict = ApiFailure(message: 'Conflicto de concurrencia', statusCode: 409, code: 'order.concurrency_conflict');
      const reloadFailure = ApiFailure(message: 'La recarga falló', statusCode: 500, code: 'orders.load_failed');
      final repository = ControllableOrdersRepository(initialOrders: <OrderEntity>[initial])
        ..updateResult = const Failure<OrderEntity>(conflict)
        ..reloadResult = const Failure<List<OrderEntity>>(reloadFailure);
      final container = ProviderContainer(overrides: [
        getDriverOrdersProvider.overrideWithValue(GetDriverOrders(repository)),
        updateOrderStatusProvider.overrideWithValue(UpdateOrderStatus(repository)),
      ]);
      addTearDown(container.dispose);

      await container.read(driverOrdersProvider.future);
      await container.read(driverOrdersProvider.notifier).updateOrderStatus(initial.id, OrderStatus.inTransit);

      final failure = container.read(driverOrdersProvider.notifier).updateFailure;
      expect(failure, isNotNull);
      expect(failure?.message, contains('Conflicto'));
      expect(failure?.message, contains('La recarga falló'));
    });
  });
}
