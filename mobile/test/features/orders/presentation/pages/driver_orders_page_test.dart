import 'dart:async';

// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/error/api_failure.dart';
import 'package:logitrack_mobile/core/error/result.dart';
import 'package:logitrack_mobile/features/orders/data/orders_providers.dart';
import 'package:logitrack_mobile/features/orders/domain/entities/order.dart';
import 'package:logitrack_mobile/features/orders/domain/repositories/orders_repository.dart';
import 'package:logitrack_mobile/features/orders/domain/usecases/update_order_status.dart';
import 'package:logitrack_mobile/features/orders/presentation/pages/driver_orders_page.dart';
import 'package:logitrack_mobile/features/orders/presentation/providers/driver_orders_provider.dart';

class LoadingOrdersNotifier extends DriverOrdersNotifier {
  final Completer<List<OrderEntity>> _completer =
      Completer<List<OrderEntity>>();

  @override
  Future<List<OrderEntity>> build() {
    return _completer.future;
  }
}

class SuccessOrdersNotifier extends DriverOrdersNotifier {
  SuccessOrdersNotifier(this.orders);

  final List<OrderEntity> orders;

  @override
  Future<List<OrderEntity>> build() async {
    return orders;
  }
}

class EmptyOrdersNotifier extends SuccessOrdersNotifier {
  EmptyOrdersNotifier() : super(<OrderEntity>[]);
}

class ErrorOrdersNotifier extends DriverOrdersNotifier {
  ErrorOrdersNotifier(this.error);

  final ApiFailure error;

  @override
  Future<List<OrderEntity>> build() async {
    throw error;
  }
}

class PendingWidgetUpdateRepository implements OrdersRepository {
  PendingWidgetUpdateRepository(this.order);

  final OrderEntity order;
  final Map<String, Completer<Result<OrderEntity>>> updateCompleters = {};

  @override
  Future<Result<List<OrderEntity>>> getDriverOrders() async =>
      Success<List<OrderEntity>>(<OrderEntity>[order]);

  @override
  Future<Result<OrderEntity>> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  ) {
    return updateCompleters
        .putIfAbsent(orderId, Completer<Result<OrderEntity>>.new)
        .future;
  }
}

OrderEntity testOrder(String id, String name) {
  return OrderEntity(
    id: id,
    customerName: name,
    deliveryAddress: 'Av. Larco 123',
    totalAmount: 150.50,
    status: OrderStatus.assigned,
    driverId: 'driver-id',
    createdAt: DateTime.utc(2026, 11, 28),
  );
}

void main() {
  testWidgets('muestra el estado de carga', (tester) async {
    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          driverOrdersProvider.overrideWith(() => LoadingOrdersNotifier()),
        ],
        child: const MaterialApp(home: DriverOrdersPage()),
      ),
    );

    await tester.pump();

    expect(find.byType(CircularProgressIndicator), findsOneWidget);
  });

  testWidgets('muestra el estado vacío', (tester) async {
    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          driverOrdersProvider.overrideWith(() => EmptyOrdersNotifier()),
        ],
        child: const MaterialApp(home: DriverOrdersPage()),
      ),
    );

    await tester.pumpAndSettle();

    expect(find.text('No hay pedidos asignados'), findsOneWidget);
  });

  testWidgets('muestra ApiFailure.message en estado de error', (tester) async {
    const error = ApiFailure(
      message: 'No fue posible cargar los pedidos',
      statusCode: 500,
      code: 'orders.load_failed',
    );

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          driverOrdersProvider.overrideWith(() => ErrorOrdersNotifier(error)),
        ],
        child: const MaterialApp(home: DriverOrdersPage()),
      ),
    );

    await tester.pumpAndSettle();

    expect(find.text('No fue posible cargar los pedidos'), findsOneWidget);
  });

  testWidgets('muestra varios pedidos', (tester) async {
    final orders = <OrderEntity>[
      testOrder('order-1', 'Juan Pérez'),
      testOrder('order-2', 'María Torres'),
    ];

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          driverOrdersProvider.overrideWith(
            () => SuccessOrdersNotifier(orders),
          ),
        ],
        child: const MaterialApp(home: DriverOrdersPage()),
      ),
    );

    await tester.pumpAndSettle();

    expect(find.text('Juan Pérez'), findsOneWidget);
    expect(find.text('María Torres'), findsOneWidget);
  });

  testWidgets(
    'notifica, deshabilita la acción y muestra el progreso mientras actualiza',
    (tester) async {
      final order = testOrder('order-1', 'Juan Pérez');
      final otherOrder = testOrder('order-2', 'María Torres');
      final repository = PendingWidgetUpdateRepository(order);
      await tester.pumpWidget(
        ProviderScope(
          overrides: [
            driverOrdersProvider.overrideWith(
              () => SuccessOrdersNotifier(<OrderEntity>[order, otherOrder]),
            ),
            updateOrderStatusProvider.overrideWithValue(
              UpdateOrderStatus(repository),
            ),
          ],
          child: const MaterialApp(home: DriverOrdersPage()),
        ),
      );
      await tester.pumpAndSettle();

      await tester.tap(
        find.widgetWithText(ElevatedButton, 'Iniciar Entrega').first,
      );
      await tester.pump();

      final actionButtons = tester
          .widgetList<ElevatedButton>(find.byType(ElevatedButton))
          .toList();
      expect(actionButtons[0].onPressed, isNull);
      expect(actionButtons[1].onPressed, isNotNull);
      expect(find.byType(LinearProgressIndicator), findsOneWidget);
      expect(find.text('Juan Pérez'), findsOneWidget);
      expect(find.text('María Torres'), findsOneWidget);

      repository.updateCompleters[order.id]!.complete(
        Success<OrderEntity>(
          OrderEntity(
            id: order.id,
            customerName: order.customerName,
            deliveryAddress: order.deliveryAddress,
            totalAmount: order.totalAmount,
            status: OrderStatus.inTransit,
            driverId: order.driverId,
            createdAt: order.createdAt,
          ),
        ),
      );
      await tester.pumpAndSettle();

      final enabledButton = tester.widget<ElevatedButton>(
        find.widgetWithText(ElevatedButton, 'Confirmar Entrega'),
      );
      expect(enabledButton.onPressed, isNotNull);
      expect(find.byType(LinearProgressIndicator), findsNothing);
      expect(find.text('Estado: En camino'), findsOneWidget);
    },
  );

  testWidgets('muestra un error HTTP y conserva el pedido visible', (
    tester,
  ) async {
    final order = testOrder('order-1', 'Juan Pérez');
    final repository = PendingWidgetUpdateRepository(order);
    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          driverOrdersProvider.overrideWith(
            () => SuccessOrdersNotifier(<OrderEntity>[order]),
          ),
          updateOrderStatusProvider.overrideWithValue(
            UpdateOrderStatus(repository),
          ),
        ],
        child: const MaterialApp(home: DriverOrdersPage()),
      ),
    );
    await tester.pumpAndSettle();

    await tester.tap(find.text('Iniciar Entrega'));
    await tester.pump();
    repository.updateCompleters[order.id]!.complete(
      const Failure<OrderEntity>(
        ApiFailure(
          message: 'El pedido no pudo actualizarse',
          statusCode: 500,
          code: 'orders.update_failed',
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('El pedido no pudo actualizarse'), findsOneWidget);
    expect(find.text('Juan Pérez'), findsOneWidget);
    expect(
      tester
          .widget<ElevatedButton>(
            find.widgetWithText(ElevatedButton, 'Iniciar Entrega'),
          )
          .onPressed,
      isNotNull,
    );
  });
}
