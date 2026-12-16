import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/error/api_failure.dart';
import '../../../../core/error/result.dart';
import '../../domain/entities/order.dart';
import '../../data/orders_providers.dart';

class DriverOrdersNotifier extends AsyncNotifier<List<OrderEntity>> {
  final Set<String> _updatingOrderIds = <String>{};
  ApiFailure? _updateFailure;

  bool isUpdatingOrder(String orderId) => _updatingOrderIds.contains(orderId);

  bool get isUpdating => _updatingOrderIds.isNotEmpty;

  ApiFailure? get updateFailure => _updateFailure;

  @override
  Future<List<OrderEntity>> build() async {
    _updatingOrderIds.clear();
    _updateFailure = null;

    final getDriverOrders = ref.read(getDriverOrdersProvider);
    final result = await getDriverOrders();

    return switch (result) {
      Success(:final value) => value,
      Failure(:final error) => throw error,
    };
  }

  Future<void> updateOrderStatus(
    String orderId,
    OrderStatus newStatus,
  ) async {
    if (_updatingOrderIds.contains(orderId)) {
      return;
    }

    final visibleOrders = state.value ?? const <OrderEntity>[];
    _updatingOrderIds.add(orderId);
    _updateFailure = null;
    state = AsyncData<List<OrderEntity>>(visibleOrders);

    final updateOrderStatus = ref.read(updateOrderStatusProvider);
    final updateResult = await updateOrderStatus(orderId, newStatus);

    switch (updateResult) {
      case Success(:final value):
        final updatedOrders = visibleOrders
            .map((order) => order.id == orderId ? value : order)
            .toList(growable: false);
        state = AsyncData<List<OrderEntity>>(updatedOrders);
      case Failure(:final error):
        if (error.statusCode == 409) {
          await _reloadAfterConflict(error);
        } else {
          _updateFailure = error;
          state = AsyncData<List<OrderEntity>>(visibleOrders);
        }
    }

    _updatingOrderIds.remove(orderId);
    final currentOrders = state.value;
    if (currentOrders != null) {
      state = AsyncData<List<OrderEntity>>(currentOrders);
    }
  }

  Future<void> _reloadAfterConflict(ApiFailure conflict) async {
    final getDriverOrders = ref.read(getDriverOrdersProvider);
    final reloadResult = await getDriverOrders();

    switch (reloadResult) {
      case Success(:final value):
        _updateFailure = conflict;
        state = AsyncData<List<OrderEntity>>(value);
      case Failure(:final error):
        _updateFailure = _reloadFailureWithConflict(conflict, error);
        final visibleOrders = state.value;
        if (visibleOrders != null) {
          state = AsyncData<List<OrderEntity>>(visibleOrders);
        }
    }
  }

  ApiFailure _reloadFailureWithConflict(
    ApiFailure conflict,
    ApiFailure reloadFailure,
  ) {
    final reloadDetail = reloadFailure.detail ?? reloadFailure.message;
    return ApiFailure(
      message: 'Conflicto ${conflict.code ?? ''}. Falló la recarga: $reloadDetail'.trim(),
      statusCode: reloadFailure.statusCode ?? conflict.statusCode,
      code: reloadFailure.code ?? conflict.code,
      title: reloadFailure.title ?? conflict.title,
      detail: reloadDetail,
      validationErrors: reloadFailure.validationErrors,
    );
  }
}

final driverOrdersProvider =
    AsyncNotifierProvider<DriverOrdersNotifier, List<OrderEntity>>(
  DriverOrdersNotifier.new,
  retry: (retryCount, error) => null,
);
