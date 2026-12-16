import '../../../../core/error/result.dart';

import '../entities/order.dart';

abstract class OrdersRepository {
  Future<Result<List<OrderEntity>>> getDriverOrders();

  Future<Result<OrderEntity>> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  );
}
