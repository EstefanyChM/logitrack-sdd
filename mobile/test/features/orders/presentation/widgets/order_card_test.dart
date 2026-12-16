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

  testWidgets('RN-04 presenta estados recibidos sin calcular transiciones', (
    tester,
  ) async {
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: OrderCard(order: orderWithStatus(OrderStatus.inTransit)),
        ),
      ),
    );

    expect(find.text('Estado: En camino'), findsOneWidget);
    expect(find.textContaining('Iniciar Entrega'), findsNothing);
    expect(find.textContaining('Confirmar Entrega'), findsNothing);
    expect(find.textContaining('Delivered'), findsNothing);
  });

  testWidgets('presenta los cuatro estados sin acciones', (tester) async {
    for (final entry in <MapEntry<OrderStatus, String>>[
      const MapEntry(OrderStatus.pending, 'Pendiente'),
      const MapEntry(OrderStatus.assigned, 'Asignado'),
      const MapEntry(OrderStatus.inTransit, 'En camino'),
      const MapEntry(OrderStatus.delivered, 'Entregado'),
    ]) {
      await tester.pumpWidget(
        MaterialApp(
          home: Scaffold(
            body: OrderCard(order: orderWithStatus(entry.key)),
          ),
        ),
      );

      expect(find.text('Estado: ${entry.value}'), findsOneWidget);
      expect(find.byType(ElevatedButton), findsNothing);
      expect(find.textContaining('Iniciar'), findsNothing);
      expect(find.textContaining('Confirmar'), findsNothing);
    }
  });
}
