enum OrderStatus {
  pending,
  assigned,
  inTransit,
  delivered,
}

class OrderEntity {
  const OrderEntity({
    required this.id,
    required this.customerName,
    required this.deliveryAddress,
    required this.totalAmount,
    required this.status,
    required this.driverId,
    required this.createdAt,
  });

  final String id;
  final String customerName;
  final String deliveryAddress;
  final double totalAmount;
  final OrderStatus status;
  final String? driverId;
  final DateTime createdAt;
}
