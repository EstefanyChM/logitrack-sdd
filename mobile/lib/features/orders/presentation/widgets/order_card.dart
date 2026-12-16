// ignore: deprecated_member_use
import 'package:flutter/material.dart';

import '../../domain/entities/order.dart';

class OrderCard extends StatelessWidget {
  const OrderCard({required this.order, super.key});

  final OrderEntity order;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: <Widget>[
            Text(
              order.customerName,
              style: Theme.of(context).textTheme.titleMedium,
            ),
            const SizedBox(height: 8),
            Text(order.deliveryAddress),
            const SizedBox(height: 8),
            Text('Importe: ${order.totalAmount.toStringAsFixed(2)} PEN'),
            const SizedBox(height: 8),
            Text('Estado: ${_statusLabel(order.status)}'),
          ],
        ),
      ),
    );
  }

  static String _statusLabel(OrderStatus status) {
    return switch (status) {
      OrderStatus.pending => 'Pendiente',
      OrderStatus.assigned => 'Asignado',
      OrderStatus.inTransit => 'En camino',
      OrderStatus.delivered => 'Entregado',
    };
  }
}
