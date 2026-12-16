import '../../../../core/error/result.dart';

import '../entities/order.dart';
import '../repositories/orders_repository.dart';

class GetDriverOrders {
  const GetDriverOrders(this._repository);

  final OrdersRepository _repository;

  Future<Result<List<OrderEntity>>> call() {
    return _repository.getDriverOrders();
  }
}
