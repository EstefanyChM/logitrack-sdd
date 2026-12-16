// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/error/api_failure.dart';
import '../../domain/entities/order.dart';
import '../providers/driver_orders_provider.dart';
import '../widgets/order_card.dart';

class DriverOrdersPage extends ConsumerWidget {
  const DriverOrdersPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final ordersState = ref.watch(driverOrdersProvider);
    final notifier = ref.watch(driverOrdersProvider.notifier);

    return Scaffold(
      appBar: AppBar(title: const Text('Pedidos')),
      body: ordersState.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (error, stackTrace) {
          final message = error is ApiFailure
              ? error.message
              : 'No fue posible cargar los pedidos';
          return Center(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Text(message, textAlign: TextAlign.center),
            ),
          );
        },
        data: (orders) {
          return Column(
            children: <Widget>[
              if (notifier.isUpdating)
                const LinearProgressIndicator(),
              if (notifier.updateFailure case final failure?)
                Padding(
                  padding: const EdgeInsets.all(12),
                  child: Text(failure.message, textAlign: TextAlign.center),
                ),
              Expanded(
                child: orders.isEmpty
                    ? const Center(child: Text('No hay pedidos asignados'))
                    : ListView.builder(
                        padding: const EdgeInsets.all(8),
                        itemCount: orders.length,
                        itemBuilder: (context, index) {
                          final order = orders[index];
                          return OrderCard(
                            order: order,
                            isUpdating:
                                notifier.isUpdatingOrder(order.id),
                            onStartDelivery: () {
                              ref
                                  .read(driverOrdersProvider.notifier)
                                  .updateOrderStatus(
                                    order.id,
                                    OrderStatus.inTransit,
                                  );
                            },
                            onConfirmDelivery: () {
                              ref
                                  .read(driverOrdersProvider.notifier)
                                  .updateOrderStatus(
                                    order.id,
                                    OrderStatus.delivered,
                                  );
                            },
                          );
                        },
                      ),
              ),
            ],
          );
        },
      ),
    );
  }
}
