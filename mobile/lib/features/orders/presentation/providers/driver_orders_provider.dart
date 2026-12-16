import 'package:flutter/foundation.dart' show visibleForTesting;
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/error/api_failure.dart';
import '../../../../core/error/result.dart';
import '../../domain/entities/order.dart';
import '../../data/orders_providers.dart';

class DriverOrdersNotifier extends AsyncNotifier<List<OrderEntity>> {
  int _successfulOrderUpdateRevision = 0;
  int _activeConflictReloads = 0;
  final Map<String, ({int revision, OrderEntity order})>
  _successfulOrderUpdates = {};

  @visibleForTesting
  int get successfulOrderUpdateCount => _successfulOrderUpdates.length;

  @override
  Future<List<OrderEntity>> build() async {
    final getDriverOrders = ref.read(getDriverOrdersProvider);
    final result = await getDriverOrders();

    return switch (result) {
      Success(:final value) => value,
      Failure(:final error) => throw error,
    };
  }

  Future<void> updateOrderStatus(String orderId, OrderStatus newStatus) async {
    final updateState = ref.read(driverOrderUpdatesProvider.notifier);
    if (!updateState.begin(orderId)) {
      return;
    }

    try {
      final visibleOrders = state.value;
      final updateOrderStatus = ref.read(updateOrderStatusProvider);
      final updateResult = await updateOrderStatus(orderId, newStatus);

      switch (updateResult) {
        case Success(:final value):
          final currentOrders =
              state.value ?? visibleOrders ?? const <OrderEntity>[];
          final revision = ++_successfulOrderUpdateRevision;
          if (_activeConflictReloads > 0) {
            _successfulOrderUpdates[orderId] = (
              revision: revision,
              order: value,
            );
          }
          state = AsyncData<List<OrderEntity>>(
            currentOrders
                .map((order) => order.id == orderId ? value : order)
                .toList(growable: false),
          );
        case Failure(:final error):
          if (error.statusCode == 409) {
            await _reloadAfterConflict(error);
          } else {
            updateState.setFailure(error);
          }
      }
    } finally {
      updateState.finish(orderId);
    }
  }

  Future<void> _reloadAfterConflict(ApiFailure conflict) async {
    final getDriverOrders = ref.read(getDriverOrdersProvider);
    final revisionAtStart = _successfulOrderUpdateRevision;
    _activeConflictReloads++;

    try {
      final reloadResult = await getDriverOrders();

      switch (reloadResult) {
        case Success(:final value):
          ref.read(driverOrderUpdatesProvider.notifier).setFailure(conflict);
          final newerOrders = Map<String, OrderEntity>.fromEntries(
            _successfulOrderUpdates.entries
                .where((entry) => entry.value.revision > revisionAtStart)
                .map((entry) => MapEntry(entry.key, entry.value.order)),
          );
          final reloadedOrderIds = value.map((order) => order.id).toSet();
          final reloadedOrders =
              value
                  .map((order) => newerOrders[order.id] ?? order)
                  .toList(growable: true)
                ..addAll(
                  newerOrders.entries
                      .where((entry) => !reloadedOrderIds.contains(entry.key))
                      .map((entry) => entry.value),
                );
          state = AsyncData<List<OrderEntity>>(reloadedOrders);
        case Failure(:final error):
          ref
              .read(driverOrderUpdatesProvider.notifier)
              .setFailure(_reloadFailureWithConflict(conflict, error));
      }
    } finally {
      _activeConflictReloads--;
      if (_activeConflictReloads == 0) {
        _successfulOrderUpdates.clear();
      }
    }
  }

  ApiFailure _reloadFailureWithConflict(
    ApiFailure conflict,
    ApiFailure reloadFailure,
  ) {
    final conflictDetail = conflict.detail ?? conflict.message;
    final reloadDetail = reloadFailure.detail ?? reloadFailure.message;
    final conflictDescription = conflict.code == null
        ? conflictDetail
        : '${conflict.code}: $conflictDetail';
    return ApiFailure(
      message: '$conflictDescription. Falló la recarga: $reloadDetail',
      statusCode: reloadFailure.statusCode ?? conflict.statusCode,
      code: reloadFailure.code ?? conflict.code,
      title: reloadFailure.title ?? conflict.title,
      detail: reloadDetail,
      validationErrors: reloadFailure.validationErrors,
    );
  }
}

class DriverOrderUpdateState {
  const DriverOrderUpdateState._({
    required this.updatingOrderIds,
    this.updateFailure,
  });

  final Set<String> updatingOrderIds;
  final ApiFailure? updateFailure;

  bool isUpdatingOrder(String orderId) => updatingOrderIds.contains(orderId);

  bool get isUpdating => updatingOrderIds.isNotEmpty;
}

class DriverOrderUpdatesNotifier extends Notifier<DriverOrderUpdateState> {
  @override
  DriverOrderUpdateState build() => DriverOrderUpdateState._(
    updatingOrderIds: Set<String>.unmodifiable(<String>{}),
  );

  bool begin(String orderId) {
    if (state.isUpdatingOrder(orderId)) {
      return false;
    }

    state = DriverOrderUpdateState._(
      updatingOrderIds: Set<String>.unmodifiable(<String>{
        ...state.updatingOrderIds,
        orderId,
      }),
      updateFailure: null,
    );
    return true;
  }

  void setFailure(ApiFailure failure) {
    state = DriverOrderUpdateState._(
      updatingOrderIds: state.updatingOrderIds,
      updateFailure: failure,
    );
  }

  void finish(String orderId) {
    state = DriverOrderUpdateState._(
      updatingOrderIds: Set<String>.unmodifiable(
        state.updatingOrderIds.where((id) => id != orderId),
      ),
      updateFailure: state.updateFailure,
    );
  }
}

final driverOrderUpdatesProvider =
    NotifierProvider<DriverOrderUpdatesNotifier, DriverOrderUpdateState>(
      DriverOrderUpdatesNotifier.new,
    );

final driverOrdersProvider =
    AsyncNotifierProvider<DriverOrdersNotifier, List<OrderEntity>>(
      DriverOrdersNotifier.new,
      retry: (retryCount, error) => null,
    );
