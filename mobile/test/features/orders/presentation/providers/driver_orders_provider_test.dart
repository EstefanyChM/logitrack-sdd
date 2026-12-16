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

class PendingUpdateOrdersRepository implements OrdersRepository {
  PendingUpdateOrdersRepository(this.initialOrders);

  final List<OrderEntity> initialOrders;
  final Map<String, Completer<Result<OrderEntity>>> updateCompleters = {};
  final List<Completer<void>> reloadStarts = <Completer<void>>[];
  final List<Completer<Result<List<OrderEntity>>>> pendingReloads =
      <Completer<Result<List<OrderEntity>>>>[];
  Result<List<OrderEntity>>? reloadResult;
  int getCalls = 0;
  int updateCalls = 0;

  @override
  Future<Result<List<OrderEntity>>> getDriverOrders() async {
    getCalls++;
    if (getCalls == 1) {
      return Success<List<OrderEntity>>(initialOrders);
    }
    final reloadIndex = getCalls - 2;
    if (reloadIndex >= 0 && reloadIndex < pendingReloads.length) {
      reloadStarts[reloadIndex].complete();
      return pendingReloads[reloadIndex].future;
    }
    return reloadResult ?? Success<List<OrderEntity>>(initialOrders);
  }

  @override
  Future<Result<OrderEntity>> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  ) {
    updateCalls++;
    return updateCompleters
        .putIfAbsent(orderId, Completer<Result<OrderEntity>>.new)
        .future;
  }
}

OrderEntity testOrder({
  String id = 'order-id',
  OrderStatus status = OrderStatus.assigned,
}) {
  return OrderEntity(
    id: id,
    customerName: 'Cliente',
    deliveryAddress: 'Dirección',
    totalAmount: 10,
    status: status,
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
        overrides: [getDriverOrdersProvider.overrideWithValue(useCase)],
      );
      addTearDown(container.dispose);

      container.listen(driverOrdersProvider, (previous, next) {});

      expect(
        container.read(driverOrdersProvider),
        isA<AsyncLoading<List<OrderEntity>>>(),
      );
    });

    test('publica una lista de pedidos con AsyncData tras Success', () async {
      final repository = PendingOrdersRepository();
      final useCase = GetDriverOrders(repository);
      final container = ProviderContainer(
        overrides: [getDriverOrdersProvider.overrideWithValue(useCase)],
      );
      addTearDown(container.dispose);

      container.listen(driverOrdersProvider, (previous, next) {});
      final order = testOrder();
      repository.ordersCompleter.complete(
        Success<List<OrderEntity>>(<OrderEntity>[order]),
      );

      final result = await container.read(driverOrdersProvider.future);

      expect(result, <OrderEntity>[order]);
      expect(
        container.read(driverOrdersProvider),
        isA<AsyncData<List<OrderEntity>>>(),
      );
    });

    test('publica AsyncData con lista vacía tras Success vacío', () async {
      final repository = PendingOrdersRepository();
      final useCase = GetDriverOrders(repository);
      final container = ProviderContainer(
        overrides: [getDriverOrdersProvider.overrideWithValue(useCase)],
      );
      addTearDown(container.dispose);

      container.listen(driverOrdersProvider, (previous, next) {});
      repository.ordersCompleter.complete(
        const Success<List<OrderEntity>>(<OrderEntity>[]),
      );

      final result = await container.read(driverOrdersProvider.future);

      expect(result, isEmpty);
      expect(
        container.read(driverOrdersProvider),
        isA<AsyncData<List<OrderEntity>>>(),
      );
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
        overrides: [getDriverOrdersProvider.overrideWithValue(useCase)],
      );
      addTearDown(container.dispose);

      final errorState = Completer<AsyncValue<List<OrderEntity>>>();
      container.listen<AsyncValue<List<OrderEntity>>>(driverOrdersProvider, (
        previous,
        next,
      ) {
        if (!errorState.isCompleted && next is AsyncError<List<OrderEntity>>) {
          errorState.complete(next);
        }
      });
      repository.ordersCompleter.complete(
        const Failure<List<OrderEntity>>(error),
      );

      final state = await errorState.future;
      expect(state, isA<AsyncError<List<OrderEntity>>>());
      expect(state.error, same(error));
    });

    test('actualización exitosa inicia entrega con InTransit', () async {
      final initial = testOrder();
      final repository = ControllableOrdersRepository(
        initialOrders: <OrderEntity>[initial],
      );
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
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(
            GetDriverOrders(repository),
          ),
          updateOrderStatusProvider.overrideWithValue(
            UpdateOrderStatus(repository),
          ),
        ],
      );
      addTearDown(container.dispose);

      await container.read(driverOrdersProvider.future);
      await container
          .read(driverOrdersProvider.notifier)
          .updateOrderStatus(initial.id, OrderStatus.inTransit);

      expect(repository.updatedOrderId, initial.id);
      expect(repository.updatedStatus, OrderStatus.inTransit);
      expect(
        container.read(driverOrdersProvider).value!.single.status,
        OrderStatus.inTransit,
      );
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
          getDriverOrdersProvider.overrideWithValue(
            GetDriverOrders(repository),
          ),
          updateOrderStatusProvider.overrideWithValue(
            UpdateOrderStatus(repository),
          ),
        ],
      );
      addTearDown(container.dispose);

      await container.read(driverOrdersProvider.future);
      await container
          .read(driverOrdersProvider.notifier)
          .updateOrderStatus(inTransit.id, OrderStatus.delivered);

      expect(repository.updatedOrderId, inTransit.id);
      expect(repository.updatedStatus, OrderStatus.delivered);
      expect(
        container.read(driverOrdersProvider).value!.single.status,
        OrderStatus.delivered,
      );
    });

    test('409 recarga la lista y no realiza otro PATCH', () async {
      final initial = testOrder();
      const conflict = ApiFailure(
        message: 'El pedido cambió simultáneamente',
        statusCode: 409,
        code: 'order.concurrency_conflict',
      );
      final repository =
          ControllableOrdersRepository(initialOrders: <OrderEntity>[initial])
            ..updateResult = const Failure<OrderEntity>(conflict)
            ..reloadResult = Success<List<OrderEntity>>(<OrderEntity>[
              OrderEntity(
                id: initial.id,
                customerName: initial.customerName,
                deliveryAddress: initial.deliveryAddress,
                totalAmount: initial.totalAmount,
                status: OrderStatus.delivered,
                driverId: initial.driverId,
                createdAt: initial.createdAt,
              ),
            ]);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(
            GetDriverOrders(repository),
          ),
          updateOrderStatusProvider.overrideWithValue(
            UpdateOrderStatus(repository),
          ),
        ],
      );
      addTearDown(container.dispose);

      await container.read(driverOrdersProvider.future);
      await container
          .read(driverOrdersProvider.notifier)
          .updateOrderStatus(initial.id, OrderStatus.inTransit);

      expect(repository.updateCalls, 1);
      expect(repository.getCalls, 2);
      expect(
        container.read(driverOrdersProvider).value!.single.status,
        OrderStatus.delivered,
      );
      expect(
        container.read(driverOrderUpdatesProvider).updateFailure,
        same(conflict),
      );
    });

    test('errores distintos de 409 no recargan', () async {
      final initial = testOrder();
      const failure = ApiFailure(
        message: 'Pedido no encontrado',
        statusCode: 404,
        code: 'order.not_found',
      );
      final repository = ControllableOrdersRepository(
        initialOrders: <OrderEntity>[initial],
      )..updateResult = const Failure<OrderEntity>(failure);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(
            GetDriverOrders(repository),
          ),
          updateOrderStatusProvider.overrideWithValue(
            UpdateOrderStatus(repository),
          ),
        ],
      );
      addTearDown(container.dispose);

      await container.read(driverOrdersProvider.future);
      await container
          .read(driverOrdersProvider.notifier)
          .updateOrderStatus(initial.id, OrderStatus.inTransit);

      expect(repository.updateCalls, 1);
      expect(repository.getCalls, 1);
      expect(
        container.read(driverOrderUpdatesProvider).updateFailure,
        same(failure),
      );
    });

    test('fallo de recarga conserva conflicto y error de recarga', () async {
      final initial = testOrder();
      const conflict = ApiFailure(
        message: 'Conflicto de concurrencia',
        statusCode: 409,
        code: 'order.concurrency_conflict',
      );
      const reloadFailure = ApiFailure(
        message: 'La recarga falló',
        statusCode: 500,
        code: 'orders.load_failed',
      );
      final repository =
          ControllableOrdersRepository(initialOrders: <OrderEntity>[initial])
            ..updateResult = const Failure<OrderEntity>(conflict)
            ..reloadResult = const Failure<List<OrderEntity>>(reloadFailure);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(
            GetDriverOrders(repository),
          ),
          updateOrderStatusProvider.overrideWithValue(
            UpdateOrderStatus(repository),
          ),
        ],
      );
      addTearDown(container.dispose);

      await container.read(driverOrdersProvider.future);
      await container
          .read(driverOrdersProvider.notifier)
          .updateOrderStatus(initial.id, OrderStatus.inTransit);

      final failure = container.read(driverOrderUpdatesProvider).updateFailure;
      expect(failure, isNotNull);
      expect(failure?.message, contains('order.concurrency_conflict'));
      expect(failure?.message, contains('Conflicto de concurrencia'));
      expect(failure?.message, contains('La recarga falló'));
    });

    test(
      'notifica el inicio de la actualización sin republicar pedidos',
      () async {
        final initial = testOrder();
        final repository = PendingUpdateOrdersRepository(<OrderEntity>[
          initial,
        ]);
        final container = ProviderContainer(
          overrides: [
            getDriverOrdersProvider.overrideWithValue(
              GetDriverOrders(repository),
            ),
            updateOrderStatusProvider.overrideWithValue(
              UpdateOrderStatus(repository),
            ),
          ],
        );
        addTearDown(container.dispose);

        final orderNotifications = <AsyncValue<List<OrderEntity>>>[];
        container.listen(driverOrdersProvider, (_, next) {
          orderNotifications.add(next);
        });
        container.listen(driverOrderUpdatesProvider, (_, _) {});
        await container.read(driverOrdersProvider.future);
        final orderNotificationCount = orderNotifications.length;

        final update = container
            .read(driverOrdersProvider.notifier)
            .updateOrderStatus(initial.id, OrderStatus.inTransit);

        expect(
          container
              .read(driverOrderUpdatesProvider)
              .isUpdatingOrder(initial.id),
          isTrue,
        );
        expect(orderNotifications, hasLength(orderNotificationCount));

        repository.updateCompleters[initial.id]!.complete(
          Success<OrderEntity>(
            testOrder(id: initial.id, status: OrderStatus.inTransit),
          ),
        );
        await update;

        expect(container.read(driverOrderUpdatesProvider).isUpdating, isFalse);
        expect(
          container.read(driverOrdersProvider).value!.single.status,
          OrderStatus.inTransit,
        );
      },
    );

    test(
      'excepción inesperada se propaga y limpia el estado de actualización',
      () async {
        final initial = testOrder();
        final repository = PendingUpdateOrdersRepository(<OrderEntity>[
          initial,
        ]);
        final container = ProviderContainer(
          overrides: [
            getDriverOrdersProvider.overrideWithValue(
              GetDriverOrders(repository),
            ),
            updateOrderStatusProvider.overrideWithValue(
              UpdateOrderStatus(repository),
            ),
          ],
        );
        addTearDown(container.dispose);
        await container.read(driverOrdersProvider.future);

        final unexpected = StateError('fallo inesperado');
        final update = container
            .read(driverOrdersProvider.notifier)
            .updateOrderStatus(initial.id, OrderStatus.inTransit);
        repository.updateCompleters[initial.id]!.completeError(unexpected);

        await expectLater(update, throwsA(same(unexpected)));
        expect(
          container
              .read(driverOrderUpdatesProvider)
              .isUpdatingOrder(initial.id),
          isFalse,
        );
        expect(container.read(driverOrdersProvider).value, <OrderEntity>[
          initial,
        ]);
      },
    );

    test('permite actualizar dos pedidos diferentes simultáneamente', () async {
      final first = testOrder(id: 'order-1');
      final second = testOrder(id: 'order-2');
      final repository = PendingUpdateOrdersRepository(<OrderEntity>[
        first,
        second,
      ]);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(
            GetDriverOrders(repository),
          ),
          updateOrderStatusProvider.overrideWithValue(
            UpdateOrderStatus(repository),
          ),
        ],
      );
      addTearDown(container.dispose);
      await container.read(driverOrdersProvider.future);

      final notifier = container.read(driverOrdersProvider.notifier);
      final firstUpdate = notifier.updateOrderStatus(
        first.id,
        OrderStatus.inTransit,
      );
      final secondUpdate = notifier.updateOrderStatus(
        second.id,
        OrderStatus.inTransit,
      );

      expect(repository.updateCalls, 2);
      expect(
        container.read(driverOrderUpdatesProvider).updatingOrderIds,
        containsAll(<String>[first.id, second.id]),
      );

      repository.updateCompleters[first.id]!.complete(
        Success<OrderEntity>(
          testOrder(id: first.id, status: OrderStatus.inTransit),
        ),
      );
      await firstUpdate;
      expect(container.read(driverOrdersProvider).value, contains(second));

      repository.updateCompleters[second.id]!.complete(
        Success<OrderEntity>(
          testOrder(id: second.id, status: OrderStatus.delivered),
        ),
      );
      await secondUpdate;

      final updatedOrders = container.read(driverOrdersProvider).value!;
      expect(
        updatedOrders.singleWhere((order) => order.id == first.id).status,
        OrderStatus.inTransit,
      );
      expect(
        updatedOrders.singleWhere((order) => order.id == second.id).status,
        OrderStatus.delivered,
      );
      expect(container.read(driverOrderUpdatesProvider).isUpdating, isFalse);
    });

    test('rechaza un segundo PATCH simultáneo para el mismo pedido', () async {
      final initial = testOrder();
      final repository = PendingUpdateOrdersRepository(<OrderEntity>[initial]);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(
            GetDriverOrders(repository),
          ),
          updateOrderStatusProvider.overrideWithValue(
            UpdateOrderStatus(repository),
          ),
        ],
      );
      addTearDown(container.dispose);
      await container.read(driverOrdersProvider.future);

      final notifier = container.read(driverOrdersProvider.notifier);
      final firstUpdate = notifier.updateOrderStatus(
        initial.id,
        OrderStatus.inTransit,
      );
      await notifier.updateOrderStatus(initial.id, OrderStatus.delivered);

      expect(repository.updateCalls, 1);
      expect(
        container.read(driverOrderUpdatesProvider).updatingOrderIds,
        <String>{initial.id},
      );

      repository.updateCompleters[initial.id]!.complete(
        Success<OrderEntity>(
          testOrder(id: initial.id, status: OrderStatus.inTransit),
        ),
      );
      await firstUpdate;
      expect(
        container.read(driverOrdersProvider).value!.single.status,
        OrderStatus.inTransit,
      );
      expect(repository.updateCalls, 1);
    });

    test(
      'inicia con IDs inmutables y mantiene la inmutabilidad al actualizar',
      () {
        final container = ProviderContainer();
        addTearDown(container.dispose);

        expect(
          () => container
              .read(driverOrderUpdatesProvider)
              .updatingOrderIds
              .add('order-1'),
          throwsUnsupportedError,
        );

        container.read(driverOrderUpdatesProvider.notifier).begin('order-1');

        expect(
          () => container
              .read(driverOrderUpdatesProvider)
              .updatingOrderIds
              .remove('order-1'),
          throwsUnsupportedError,
        );
      },
    );

    test(
      'un nuevo inicio limpia el error y conserva otros IDs activos',
      () async {
        final first = testOrder(id: 'order-1');
        final second = testOrder(id: 'order-2');
        final third = testOrder(id: 'order-3');
        final repository = PendingUpdateOrdersRepository(<OrderEntity>[
          first,
          second,
          third,
        ]);
        final container = ProviderContainer(
          overrides: [
            getDriverOrdersProvider.overrideWithValue(
              GetDriverOrders(repository),
            ),
            updateOrderStatusProvider.overrideWithValue(
              UpdateOrderStatus(repository),
            ),
          ],
        );
        addTearDown(container.dispose);
        await container.read(driverOrdersProvider.future);

        final notifier = container.read(driverOrdersProvider.notifier);
        final firstUpdate = notifier.updateOrderStatus(
          first.id,
          OrderStatus.inTransit,
        );
        final secondUpdate = notifier.updateOrderStatus(
          second.id,
          OrderStatus.inTransit,
        );
        const failure = ApiFailure(
          message: 'El pedido no pudo actualizarse',
          statusCode: 500,
          code: 'orders.update_failed',
        );
        repository.updateCompleters[first.id]!.complete(
          const Failure<OrderEntity>(failure),
        );
        await firstUpdate;

        expect(
          container.read(driverOrderUpdatesProvider).updateFailure,
          same(failure),
        );
        expect(
          container.read(driverOrderUpdatesProvider).updatingOrderIds,
          <String>{second.id},
        );

        final thirdUpdate = notifier.updateOrderStatus(
          third.id,
          OrderStatus.inTransit,
        );

        expect(
          container.read(driverOrderUpdatesProvider).updateFailure,
          isNull,
        );
        expect(
          container.read(driverOrderUpdatesProvider).updatingOrderIds,
          <String>{second.id, third.id},
        );

        repository.updateCompleters[second.id]!.complete(
          Success<OrderEntity>(
            testOrder(id: second.id, status: OrderStatus.inTransit),
          ),
        );
        repository.updateCompleters[third.id]!.complete(
          Success<OrderEntity>(
            testOrder(id: third.id, status: OrderStatus.inTransit),
          ),
        );
        await Future.wait(<Future<void>>[secondUpdate, thirdUpdate]);
      },
    );

    test('finish de otra operación conserva el error existente', () async {
      final failedOrder = testOrder(id: 'order-1');
      final pendingOrder = testOrder(id: 'order-2');
      final repository = PendingUpdateOrdersRepository(<OrderEntity>[
        failedOrder,
        pendingOrder,
      ]);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(
            GetDriverOrders(repository),
          ),
          updateOrderStatusProvider.overrideWithValue(
            UpdateOrderStatus(repository),
          ),
        ],
      );
      addTearDown(container.dispose);
      await container.read(driverOrdersProvider.future);

      final notifier = container.read(driverOrdersProvider.notifier);
      final failedUpdate = notifier.updateOrderStatus(
        failedOrder.id,
        OrderStatus.inTransit,
      );
      final successfulUpdate = notifier.updateOrderStatus(
        pendingOrder.id,
        OrderStatus.inTransit,
      );
      const failure = ApiFailure(
        message: 'Fallo en el primer pedido',
        statusCode: 500,
        code: 'orders.update_failed',
      );
      repository.updateCompleters[failedOrder.id]!.complete(
        const Failure<OrderEntity>(failure),
      );
      await failedUpdate;

      repository.updateCompleters[pendingOrder.id]!.complete(
        Success<OrderEntity>(
          testOrder(id: pendingOrder.id, status: OrderStatus.inTransit),
        ),
      );
      await successfulUpdate;

      expect(
        container.read(driverOrderUpdatesProvider).updateFailure,
        same(failure),
      );
      expect(container.read(driverOrderUpdatesProvider).isUpdating, isFalse);
    });

    test(
      'conserva ambos éxitos cuando la segunda respuesta llega primero',
      () async {
        final first = testOrder(id: 'order-1');
        final second = testOrder(id: 'order-2');
        final repository = PendingUpdateOrdersRepository(<OrderEntity>[
          first,
          second,
        ]);
        final container = ProviderContainer(
          overrides: [
            getDriverOrdersProvider.overrideWithValue(
              GetDriverOrders(repository),
            ),
            updateOrderStatusProvider.overrideWithValue(
              UpdateOrderStatus(repository),
            ),
          ],
        );
        addTearDown(container.dispose);
        await container.read(driverOrdersProvider.future);

        final notifier = container.read(driverOrdersProvider.notifier);
        final firstUpdate = notifier.updateOrderStatus(
          first.id,
          OrderStatus.inTransit,
        );
        final secondUpdate = notifier.updateOrderStatus(
          second.id,
          OrderStatus.inTransit,
        );

        repository.updateCompleters[second.id]!.complete(
          Success<OrderEntity>(
            testOrder(id: second.id, status: OrderStatus.delivered),
          ),
        );
        await secondUpdate;
        repository.updateCompleters[first.id]!.complete(
          Success<OrderEntity>(
            testOrder(id: first.id, status: OrderStatus.inTransit),
          ),
        );
        await firstUpdate;

        final updatedOrders = container.read(driverOrdersProvider).value!;
        expect(
          updatedOrders.singleWhere((order) => order.id == first.id).status,
          OrderStatus.inTransit,
        );
        expect(
          updatedOrders.singleWhere((order) => order.id == second.id).status,
          OrderStatus.delivered,
        );
      },
    );

    test(
      'una recarga 409 tardía no revierte un PATCH exitoso posterior',
      () async {
        final conflictedOrder = testOrder(id: 'order-1');
        final successfullyUpdatedOrder = testOrder(id: 'order-2');
        final repository =
            PendingUpdateOrdersRepository(<OrderEntity>[
                conflictedOrder,
                successfullyUpdatedOrder,
              ])
              ..pendingReloads.add(Completer<Result<List<OrderEntity>>>())
              ..reloadStarts.add(Completer<void>());
        final container = ProviderContainer(
          overrides: [
            getDriverOrdersProvider.overrideWithValue(
              GetDriverOrders(repository),
            ),
            updateOrderStatusProvider.overrideWithValue(
              UpdateOrderStatus(repository),
            ),
          ],
        );
        addTearDown(container.dispose);
        await container.read(driverOrdersProvider.future);

        final notifier = container.read(driverOrdersProvider.notifier);
        final conflictUpdate = notifier.updateOrderStatus(
          conflictedOrder.id,
          OrderStatus.inTransit,
        );
        const conflict = ApiFailure(
          message: 'Conflicto de concurrencia',
          statusCode: 409,
          code: 'order.concurrency_conflict',
        );
        repository.updateCompleters[conflictedOrder.id]!.complete(
          const Failure<OrderEntity>(conflict),
        );
        await repository.reloadStarts.first.future;

        final successfulUpdate = notifier.updateOrderStatus(
          successfullyUpdatedOrder.id,
          OrderStatus.inTransit,
        );
        repository.updateCompleters[successfullyUpdatedOrder.id]!.complete(
          Success<OrderEntity>(
            testOrder(
              id: successfullyUpdatedOrder.id,
              status: OrderStatus.delivered,
            ),
          ),
        );
        await successfulUpdate;

        repository.pendingReloads.first.complete(
          Success<List<OrderEntity>>(<OrderEntity>[
            testOrder(id: conflictedOrder.id, status: OrderStatus.delivered),
            successfullyUpdatedOrder,
          ]),
        );
        await conflictUpdate;

        final updatedOrders = container.read(driverOrdersProvider).value!;
        expect(
          updatedOrders
              .singleWhere((order) => order.id == conflictedOrder.id)
              .status,
          OrderStatus.delivered,
        );
        expect(
          updatedOrders
              .singleWhere((order) => order.id == successfullyUpdatedOrder.id)
              .status,
          OrderStatus.delivered,
        );
        expect(
          container.read(driverOrderUpdatesProvider).updateFailure,
          same(conflict),
        );
      },
    );

    test('cada recarga 409 conserva el PATCH exitoso y limpia el registro al final', () async {
      final firstConflictedOrder = testOrder(id: 'order-1');
      final secondConflictedOrder = testOrder(id: 'order-2');
      final successfullyUpdatedOrder = testOrder(id: 'order-3');
      final repository =
          PendingUpdateOrdersRepository(<OrderEntity>[
              firstConflictedOrder,
              secondConflictedOrder,
              successfullyUpdatedOrder,
            ])
            ..pendingReloads.addAll(<Completer<Result<List<OrderEntity>>>>[
              Completer<Result<List<OrderEntity>>>(),
              Completer<Result<List<OrderEntity>>>(),
            ])
            ..reloadStarts.addAll(<Completer<void>>[
              Completer<void>(),
              Completer<void>(),
            ]);
      final container = ProviderContainer(
        overrides: [
          getDriverOrdersProvider.overrideWithValue(
            GetDriverOrders(repository),
          ),
          updateOrderStatusProvider.overrideWithValue(
            UpdateOrderStatus(repository),
          ),
        ],
      );
      addTearDown(container.dispose);
      await container.read(driverOrdersProvider.future);

      final notifier = container.read(driverOrdersProvider.notifier);
      final firstConflictUpdate = notifier.updateOrderStatus(
        firstConflictedOrder.id,
        OrderStatus.inTransit,
      );
      final secondConflictUpdate = notifier.updateOrderStatus(
        secondConflictedOrder.id,
        OrderStatus.inTransit,
      );
      const conflict = ApiFailure(
        message: 'Conflicto de concurrencia',
        statusCode: 409,
        code: 'order.concurrency_conflict',
      );

      repository.updateCompleters[firstConflictedOrder.id]!.complete(
        const Failure<OrderEntity>(conflict),
      );
      await repository.reloadStarts[0].future;
      repository.updateCompleters[secondConflictedOrder.id]!.complete(
        const Failure<OrderEntity>(conflict),
      );
      await repository.reloadStarts[1].future;

      final successfulUpdate = notifier.updateOrderStatus(
        successfullyUpdatedOrder.id,
        OrderStatus.inTransit,
      );
      repository.updateCompleters[successfullyUpdatedOrder.id]!.complete(
        Success<OrderEntity>(
          testOrder(
            id: successfullyUpdatedOrder.id,
            status: OrderStatus.delivered,
          ),
        ),
      );
      await successfulUpdate;
      expect(notifier.successfulOrderUpdateCount, 1);

      final staleReload = <OrderEntity>[
        firstConflictedOrder,
        secondConflictedOrder,
        successfullyUpdatedOrder,
      ];
      repository.pendingReloads[0].complete(
        Success<List<OrderEntity>>(staleReload),
      );
      await firstConflictUpdate;

      expect(notifier.successfulOrderUpdateCount, 1);
      expect(
        container
            .read(driverOrdersProvider)
            .value!
            .singleWhere((order) => order.id == successfullyUpdatedOrder.id)
            .status,
        OrderStatus.delivered,
      );

      repository.pendingReloads[1].complete(
        Success<List<OrderEntity>>(staleReload),
      );
      await secondConflictUpdate;

      expect(notifier.successfulOrderUpdateCount, 0);
      expect(
        container
            .read(driverOrdersProvider)
            .value!
            .singleWhere((order) => order.id == successfullyUpdatedOrder.id)
            .status,
        OrderStatus.delivered,
      );
    });

    test(
      'prevalece la última respuesta GET completada entre recargas 409 concurrentes',
      () async {
        final firstConflictedOrder = testOrder(id: 'order-1');
        final secondConflictedOrder = testOrder(id: 'order-2');
        final untouchedOrder = testOrder(id: 'order-3');
        final initialOrders = <OrderEntity>[
          firstConflictedOrder,
          secondConflictedOrder,
          untouchedOrder,
        ];
        final repository = PendingUpdateOrdersRepository(initialOrders)
          ..pendingReloads.addAll(<Completer<Result<List<OrderEntity>>>>[
            Completer<Result<List<OrderEntity>>>(),
            Completer<Result<List<OrderEntity>>>(),
          ])
          ..reloadStarts.addAll(<Completer<void>>[
            Completer<void>(),
            Completer<void>(),
          ]);
        final container = ProviderContainer(
          overrides: [
            getDriverOrdersProvider.overrideWithValue(
              GetDriverOrders(repository),
            ),
            updateOrderStatusProvider.overrideWithValue(
              UpdateOrderStatus(repository),
            ),
          ],
        );
        addTearDown(container.dispose);
        await container.read(driverOrdersProvider.future);

        final notifier = container.read(driverOrdersProvider.notifier);
        final firstConflictUpdate = notifier.updateOrderStatus(
          firstConflictedOrder.id,
          OrderStatus.inTransit,
        );
        final secondConflictUpdate = notifier.updateOrderStatus(
          secondConflictedOrder.id,
          OrderStatus.inTransit,
        );
        const conflict = ApiFailure(
          message: 'Conflicto de concurrencia',
          statusCode: 409,
          code: 'order.concurrency_conflict',
        );

        repository.updateCompleters[firstConflictedOrder.id]!.complete(
          const Failure<OrderEntity>(conflict),
        );
        await repository.reloadStarts[0].future;
        repository.updateCompleters[secondConflictedOrder.id]!.complete(
          const Failure<OrderEntity>(conflict),
        );
        await repository.reloadStarts[1].future;

        repository.pendingReloads[1].complete(
          Success<List<OrderEntity>>(<OrderEntity>[
            firstConflictedOrder,
            secondConflictedOrder,
            testOrder(id: untouchedOrder.id, status: OrderStatus.delivered),
          ]),
        );
        await secondConflictUpdate;

        expect(
          container
              .read(driverOrdersProvider)
              .value!
              .singleWhere((order) => order.id == untouchedOrder.id)
              .status,
          OrderStatus.delivered,
        );

        repository.pendingReloads[0].complete(
          Success<List<OrderEntity>>(initialOrders),
        );
        await firstConflictUpdate;

        expect(
          container
              .read(driverOrdersProvider)
              .value!
              .singleWhere((order) => order.id == untouchedOrder.id)
              .status,
          OrderStatus.assigned,
        );
        expect(notifier.successfulOrderUpdateCount, 0);
      },
    );
  });
}
