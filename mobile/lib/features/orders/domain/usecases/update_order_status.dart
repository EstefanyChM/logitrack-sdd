import '../../../../core/error/result.dart';

import '../entities/order.dart';
import '../repositories/orders_repository.dart';

class UpdateOrderStatus {
  const UpdateOrderStatus(this._repository);

  final OrdersRepository _repository;

  Future<Result<OrderEntity>> call(
    String orderId,
    OrderStatus newStatus,
  ) {
    return _repository.updateOrderStatus(orderId, newStatus);
  }
}
