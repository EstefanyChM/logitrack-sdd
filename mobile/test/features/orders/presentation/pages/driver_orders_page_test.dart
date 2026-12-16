import 'dart:async';

// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/error/api_failure.dart';
import 'package:logitrack_mobile/features/orders/domain/entities/order.dart';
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
}
