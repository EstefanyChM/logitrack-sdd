import type { OrderStatus } from './order-status.model';

export interface Order {
  id: string;
  customerName: string;
  deliveryAddress: string;
  totalAmount: number;
  status: OrderStatus;
  driverId: string | null;
  createdAt: string;
}
