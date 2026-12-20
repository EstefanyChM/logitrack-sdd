// ignore: deprecated_member_use
import 'package:flutter/material.dart';

import '../../domain/entities/order.dart';

class OrderCard extends StatelessWidget {
  const OrderCard({
    required this.order,
    this.onStartDelivery,
    this.onConfirmDelivery,
    this.isUpdating = false,
    super.key,
  });

  final OrderEntity order;
  final VoidCallback? onStartDelivery;
  final VoidCallback? onConfirmDelivery;
  final bool isUpdating;

  @override
  Widget build(BuildContext context) {
    final actionLabel = _actionLabel(order.status);
    final actionCallback = _callbackForStatus(order.status);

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
            if (actionLabel != null) ...<Widget>[
              const SizedBox(height: 12),
              Align(
                alignment: Alignment.centerRight,
                child: ElevatedButton(
                  onPressed: isUpdating ? null : actionCallback,
                  child: Text(actionLabel),
                ),
              ),
            ],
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

  static String? _actionLabel(OrderStatus status) {
    return switch (status) {
      OrderStatus.assigned => 'Iniciar Entrega',
      OrderStatus.inTransit => 'Confirmar Entrega',
      OrderStatus.pending || OrderStatus.delivered => null,
    };
  }

  VoidCallback? _callbackForStatus(OrderStatus status) {
    return switch (status) {
      OrderStatus.assigned => onStartDelivery,
      OrderStatus.inTransit => onConfirmDelivery,
      OrderStatus.pending || OrderStatus.delivered => null,
    };
  }
}
