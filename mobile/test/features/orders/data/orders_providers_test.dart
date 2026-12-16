import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/error/api_failure.dart';
import 'package:logitrack_mobile/core/error/result.dart';
import 'package:logitrack_mobile/features/orders/data/datasources/orders_datasource.dart';
import 'package:logitrack_mobile/features/orders/data/models/order_model.dart';
import 'package:logitrack_mobile/features/orders/data/orders_providers.dart';
import 'package:logitrack_mobile/features/orders/data/repositories/orders_repository_impl.dart';
import 'package:logitrack_mobile/features/orders/domain/entities/order.dart';
import 'package:logitrack_mobile/features/orders/domain/repositories/orders_repository.dart';
import 'package:logitrack_mobile/features/orders/domain/usecases/get_driver_orders.dart';
import 'package:logitrack_mobile/features/orders/domain/usecases/update_order_status.dart';

class FakeOrdersDatasource extends OrdersDatasource {
  FakeOrdersDatasource() : super(Dio());

  bool getCalled = false;
  bool updateCalled = false;
  Result<List<OrderModel>> getResult = const Success<List<OrderModel>>(
    <OrderModel>[],
  );
  Result<OrderModel>? updateResult;

  @override
  Future<Result<List<OrderModel>>> getDriverOrders() async {
    getCalled = true;
    return getResult;
  }

  @override
  Future<Result<OrderModel>> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  ) async {
    updateCalled = true;
    return updateResult ??
        Success<OrderModel>(
          OrderModel.fromJson(<String, dynamic>{
            'id': orderId,
            'customerName': 'Cliente',
            'deliveryAddress': 'Dirección',
            'totalAmount': 10,
            'status': 'InTransit',
            'driverId': 'driver-id',
            'createdAt': '2026-11-28T18:00:00Z',
          }),
        );
  }
}

class FakeOrdersRepository implements OrdersRepository {
  bool getCalled = false;
  bool updateCalled = false;
  String? updatedOrderId;
  OrderStatus? updatedStatus;

  @override
  Future<Result<List<OrderEntity>>> getDriverOrders() async {
    getCalled = true;
    return const Success<List<OrderEntity>>(<OrderEntity>[]);
  }

  @override
  Future<Result<OrderEntity>> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  ) async {
    updateCalled = true;
    updatedOrderId = orderId;
    updatedStatus = newStatus;
    return Success<OrderEntity>(
      OrderEntity(
        id: orderId,
        customerName: 'Cliente',
        deliveryAddress: 'Dirección',
        totalAmount: 10,
        status: OrderStatus.inTransit,
        driverId: 'driver-id',
        createdAt: DateTime.utc(2026, 11, 28),
      ),
    );
  }
}

void main() {
  group('Orders providers', () {
    test('repositorio impl recibe el datasource mediante inyección', () async {
      final datasource = FakeOrdersDatasource();
      final container = ProviderContainer(
        overrides: [
          ordersDatasourceProvider.overrideWithValue(datasource),
        ],
      );
      addTearDown(container.dispose);

      final implementation = container.read(ordersRepositoryImplProvider);
      final repository = container.read(ordersRepositoryProvider);

      expect(implementation, isA<OrdersRepositoryImpl>());
      expect(repository, same(implementation));

      final result = await implementation.getDriverOrders();

      expect(datasource.getCalled, isTrue);
      expect(result, isA<Success<List<OrderEntity>>>());
    });

    test('repository mapping mapea update al dominio', () async {
      final datasource = FakeOrdersDatasource();
      final container = ProviderContainer(
        overrides: [
          ordersDatasourceProvider.overrideWithValue(datasource),
        ],
      );
      addTearDown(container.dispose);

      final repository = container.read(ordersRepositoryImplProvider);
      final result = await repository.updateOrderStatus(
        'order-id',
        OrderStatus.inTransit,
      );

      expect(datasource.updateCalled, isTrue);
      expect(result, isA<Success<OrderEntity>>());
      expect((result as Success<OrderEntity>).value.status, OrderStatus.inTransit);
    });

    test('casos de uso reciben el repositorio abstracto inyectado', () async {
      final repository = FakeOrdersRepository();
      final container = ProviderContainer(
        overrides: [
          ordersRepositoryProvider.overrideWithValue(repository),
        ],
      );
      addTearDown(container.dispose);

      final getOrders = container.read(getDriverOrdersProvider);
      final updateStatus = container.read(updateOrderStatusProvider);

      expect(getOrders, isA<GetDriverOrders>());
      expect(updateStatus, isA<UpdateOrderStatus>());

      await getOrders();
      await updateStatus('order-id', OrderStatus.delivered);

      expect(repository.getCalled, isTrue);
      expect(repository.updateCalled, isTrue);
      expect(repository.updatedOrderId, 'order-id');
      expect(repository.updatedStatus, OrderStatus.delivered);
    });

    test('overrides evitan inicializar el grafo Dio real', () {
      final repository = FakeOrdersRepository();
      final container = ProviderContainer(
        overrides: [
          ordersRepositoryProvider.overrideWithValue(repository),
        ],
      );
      addTearDown(container.dispose);

      expect(container.read(getDriverOrdersProvider), isA<GetDriverOrders>());
      expect(container.read(updateOrderStatusProvider), isA<UpdateOrderStatus>());
    });

    test('providers no generan implementaciones duplicadas', () {
      final datasource = FakeOrdersDatasource();
      final container = ProviderContainer(
        overrides: [
          ordersDatasourceProvider.overrideWithValue(datasource),
        ],
      );
      addTearDown(container.dispose);

      final first = container.read(ordersRepositoryImplProvider);
      final second = container.read(ordersRepositoryImplProvider);

      expect(first, same(second));
    });

    test('propaga Failure de getDriverOrders conservando el error', () async {
      const error = ApiFailure(
        message: 'No fue posible cargar pedidos',
        statusCode: 500,
        code: 'unexpected',
      );
      final datasource = FakeOrdersDatasource()
        ..getResult = const Failure<List<OrderModel>>(error);
      final repository = OrdersRepositoryImpl(datasource);

      final result = await repository.getDriverOrders();

      expect(result, isA<Failure<List<OrderEntity>>>());
      expect((result as Failure<List<OrderEntity>>).error, same(error));
    });

    test('propaga Failure de updateOrderStatus conservando el error', () async {
      const error = ApiFailure(
        message: 'Pedido no encontrado',
        statusCode: 404,
        code: 'order.not_found',
      );
      final datasource = FakeOrdersDatasource()
        ..updateResult = const Failure<OrderModel>(error);
      final repository = OrdersRepositoryImpl(datasource);

      final result = await repository.updateOrderStatus(
        'missing-order',
        OrderStatus.delivered,
      );

      expect(result, isA<Failure<OrderEntity>>());
      expect((result as Failure<OrderEntity>).error, same(error));
    });
  });
}
