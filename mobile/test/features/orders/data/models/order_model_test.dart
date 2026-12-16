import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/features/orders/data/models/order_model.dart';
import 'package:logitrack_mobile/features/orders/domain/entities/order.dart';

void main() {
  group('OrderModel', () {
    test('convierte los campos de respuesta y el identificador', () {
      final model = OrderModel.fromJson(<String, dynamic>{
        'id': '3fa85f64-5717-4562-b3fc-2c963f66afa6',
        'customerName': 'Juan Pérez',
        'deliveryAddress': 'Av. Larco 123',
        'totalAmount': 150.50,
        'status': 'Assigned',
        'driverId': 'fa85f645-7174-4562-b3fc-2c963f66afa6',
        'createdAt': '2026-11-28T18:00:00Z',
      });

      final entity = model.toEntity();

      expect(entity.id, '3fa85f64-5717-4562-b3fc-2c963f66afa6');
      expect(entity.customerName, 'Juan Pérez');
      expect(entity.deliveryAddress, 'Av. Larco 123');
      expect(entity.totalAmount, 150.50);
      expect(entity.status, OrderStatus.assigned);
      expect(entity.driverId, 'fa85f645-7174-4562-b3fc-2c963f66afa6');
      expect(entity.createdAt, DateTime.utc(2026, 11, 28, 18));
    });

    test('convierte los cuatro estados válidos', () {
      final statuses = <String, OrderStatus>{
        'Pending': OrderStatus.pending,
        'Assigned': OrderStatus.assigned,
        'InTransit': OrderStatus.inTransit,
        'Delivered': OrderStatus.delivered,
      };

      for (final entry in statuses.entries) {
        final model = OrderModel.fromJson(<String, dynamic>{
          'id': 'order-id',
          'customerName': 'Cliente',
          'deliveryAddress': 'Dirección',
          'totalAmount': 1,
          'status': entry.key,
          'driverId': null,
          'createdAt': '2026-11-28T18:00:00Z',
        });

        expect(model.toEntity().status, entry.value);
      }
    });

    test('maneja driverId anulable', () {
      final model = OrderModel.fromJson(<String, dynamic>{
        'id': 'order-id',
        'customerName': 'Cliente',
        'deliveryAddress': 'Dirección',
        'totalAmount': 10,
        'status': 'Pending',
        'driverId': null,
        'createdAt': '2026-11-28T18:00:00Z',
      });

      expect(model.toEntity().driverId, isNull);
    });

    test('rechaza un estado desconocido', () {
      expect(
        () => OrderModel.fromJson(<String, dynamic>{
          'id': 'order-id',
          'customerName': 'Cliente',
          'deliveryAddress': 'Dirección',
          'totalAmount': 10,
          'status': 'Unknown',
          'driverId': null,
          'createdAt': '2026-11-28T18:00:00Z',
        }).toEntity(),
        throwsFormatException,
      );
    });
  });
}
