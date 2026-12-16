// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/features/orders/domain/entities/order.dart';
import 'package:logitrack_mobile/features/orders/presentation/widgets/order_card.dart';

OrderEntity orderWithStatus(OrderStatus status) {
  return OrderEntity(
    id: 'order-id',
    customerName: 'Juan Pérez',
    deliveryAddress: 'Av. Larco 123',
    totalAmount: 150.50,
    status: status,
    driverId: 'driver-id',
    createdAt: DateTime.utc(2026, 11, 28),
  );
}

void main() {
  testWidgets('presenta los datos principales del pedido', (tester) async {
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: OrderCard(order: orderWithStatus(OrderStatus.assigned)),
        ),
      ),
    );

    expect(find.text('Juan Pérez'), findsOneWidget);
    expect(find.text('Av. Larco 123'), findsOneWidget);
    expect(find.text('Importe: 150.50 PEN'), findsOneWidget);
    expect(find.text('Estado: Asignado'), findsOneWidget);
  });

  testWidgets('Assigned muestra Iniciar Entrega y conserva el estado', (
    tester,
  ) async {
    final order = orderWithStatus(OrderStatus.assigned);
    var callbackCount = 0;

    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: OrderCard(
            order: order,
            onStartDelivery: () => callbackCount++,
          ),
        ),
      ),
    );

    expect(find.text('Estado: Asignado'), findsOneWidget);
    expect(find.text('Iniciar Entrega'), findsOneWidget);
    expect(find.text('Confirmar Entrega'), findsNothing);

    await tester.tap(find.text('Iniciar Entrega'));

    expect(callbackCount, 1);
    expect(order.status, OrderStatus.assigned);
  });

  testWidgets('InTransit muestra Confirmar Entrega y nunca inicia', (
    tester,
  ) async {
    final order = orderWithStatus(OrderStatus.inTransit);
    var callbackCount = 0;

    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: OrderCard(
            order: order,
            onConfirmDelivery: () => callbackCount++,
          ),
        ),
      ),
    );

    expect(find.text('Estado: En camino'), findsOneWidget);
    expect(find.text('Confirmar Entrega'), findsOneWidget);
    expect(find.text('Iniciar Entrega'), findsNothing);

    await tester.tap(find.text('Confirmar Entrega'));

    expect(callbackCount, 1);
    expect(order.status, OrderStatus.inTransit);
  });

  testWidgets('Pending no muestra acción', (tester) async {
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: OrderCard(order: orderWithStatus(OrderStatus.pending)),
        ),
      ),
    );

    expect(find.text('Estado: Pendiente'), findsOneWidget);
    expect(find.byType(ElevatedButton), findsNothing);
  });

  testWidgets('Delivered no muestra acción', (tester) async {
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: OrderCard(order: orderWithStatus(OrderStatus.delivered)),
        ),
      ),
    );

    expect(find.text('Estado: Entregado'), findsOneWidget);
    expect(find.byType(ElevatedButton), findsNothing);
  });

  testWidgets('RN-04 nunca calcula ni valida transiciones', (tester) async {
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: OrderCard(order: orderWithStatus(OrderStatus.delivered)),
        ),
      ),
    );

    expect(find.text('Estado: Entregado'), findsOneWidget);
    expect(find.text('Iniciar Entrega'), findsNothing);
    expect(find.text('Confirmar Entrega'), findsNothing);
  });

  testWidgets('bloquea la acción cuando el pedido está actualizándose', (tester) async {
    var callbackCount = 0;
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: OrderCard(
            order: orderWithStatus(OrderStatus.assigned),
            isUpdating: true,
            onStartDelivery: () => callbackCount++,
          ),
        ),
      ),
    );

    final button = tester.widget<ElevatedButton>(find.widgetWithText(ElevatedButton, 'Iniciar Entrega'));
    expect(button.onPressed, isNull);
    await tester.tap(find.text('Iniciar Entrega'));
    expect(callbackCount, 0);
  });
}
