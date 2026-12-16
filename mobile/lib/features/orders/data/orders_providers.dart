import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/dio_provider.dart';
import '../domain/repositories/orders_repository.dart';
import '../domain/usecases/get_driver_orders.dart';
import '../domain/usecases/update_order_status.dart';
import 'datasources/orders_datasource.dart';
import 'repositories/orders_repository_impl.dart';

final ordersDatasourceProvider = Provider<OrdersDatasource>((ref) {
  final dio = ref.watch(dioProvider);
  return OrdersDatasource(dio);
});

final ordersRepositoryImplProvider = Provider<OrdersRepositoryImpl>((ref) {
  final datasource = ref.watch(ordersDatasourceProvider);
  return OrdersRepositoryImpl(datasource);
});

final ordersRepositoryProvider = Provider<OrdersRepository>((ref) {
  return ref.watch(ordersRepositoryImplProvider);
});

final getDriverOrdersProvider = Provider<GetDriverOrders>((ref) {
  final repository = ref.watch(ordersRepositoryProvider);
  return GetDriverOrders(repository);
});

final updateOrderStatusProvider = Provider<UpdateOrderStatus>((ref) {
  final repository = ref.watch(ordersRepositoryProvider);
  return UpdateOrderStatus(repository);
});
