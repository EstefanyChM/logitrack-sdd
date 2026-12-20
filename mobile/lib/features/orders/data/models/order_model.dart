import '../../domain/entities/order.dart';

class OrderModel {
  const OrderModel({
    required this.id,
    required this.customerName,
    required this.deliveryAddress,
    required this.totalAmount,
    required this.status,
    required this.driverId,
    required this.createdAt,
  });

  factory OrderModel.fromJson(Map<String, dynamic> json) {
    final id = json['id'];
    final customerName = json['customerName'];
    final deliveryAddress = json['deliveryAddress'];
    final totalAmount = json['totalAmount'];
    final status = json['status'];
    final createdAt = json['createdAt'];

    if (id is! String ||
        customerName is! String ||
        deliveryAddress is! String ||
        totalAmount is! num ||
        status is! String ||
        createdAt is! String) {
      throw const FormatException('Respuesta de pedido inválida');
    }

    final driverId = json['driverId'];
    if (driverId != null && driverId is! String) {
      throw const FormatException('Respuesta de pedido inválida');
    }

    final parsedCreatedAt = DateTime.tryParse(createdAt);
    if (parsedCreatedAt == null) {
      throw const FormatException('createdAt inválido');
    }

    return OrderModel(
      id: id,
      customerName: customerName,
      deliveryAddress: deliveryAddress,
      totalAmount: totalAmount.toDouble(),
      status: status,
      driverId: driverId as String?,
      createdAt: parsedCreatedAt,
    );
  }

  final String id;
  final String customerName;
  final String deliveryAddress;
  final double totalAmount;
  final String status;
  final String? driverId;
  final DateTime createdAt;

  OrderEntity toEntity() {
    return OrderEntity(
      id: id,
      customerName: customerName,
      deliveryAddress: deliveryAddress,
      totalAmount: totalAmount,
      status: _statusFromJson(status),
      driverId: driverId,
      createdAt: createdAt.toUtc(),
    );
  }

  static OrderStatus _statusFromJson(String value) {
    return switch (value) {
      'Pending' => OrderStatus.pending,
      'Assigned' => OrderStatus.assigned,
      'InTransit' => OrderStatus.inTransit,
      'Delivered' => OrderStatus.delivered,
      _ => throw FormatException('Estado de pedido desconocido: $value'),
    };
  }
}
