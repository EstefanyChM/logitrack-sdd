import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/error/result.dart';
import '../../domain/entities/order.dart';
import '../../data/orders_providers.dart';

class DriverOrdersNotifier extends AsyncNotifier<List<OrderEntity>> {
  @override
  Future<List<OrderEntity>> build() async {
    final getDriverOrders = ref.read(getDriverOrdersProvider);
    final result = await getDriverOrders();

    return switch (result) {
      Success(:final value) => value,
      Failure(:final error) => throw error,
    };
  }
}

final driverOrdersProvider =
    AsyncNotifierProvider<DriverOrdersNotifier, List<OrderEntity>>(
  DriverOrdersNotifier.new,
  retry: (retryCount, error) => null,
);
