// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/error/api_failure.dart';
import '../providers/driver_orders_provider.dart';
import '../widgets/order_card.dart';

class DriverOrdersPage extends ConsumerWidget {
  const DriverOrdersPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final ordersState = ref.watch(driverOrdersProvider);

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
          if (orders.isEmpty) {
            return const Center(child: Text('No hay pedidos asignados'));
          }

          return ListView.builder(
            padding: const EdgeInsets.all(8),
            itemCount: orders.length,
            itemBuilder: (context, index) {
              return OrderCard(order: orders[index]);
            },
          );
        },
      ),
    );
  }
}
