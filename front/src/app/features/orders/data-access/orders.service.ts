import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/config/api.config';
import { BaseCrudService } from '../../../shared/data-access/base-crud.service';
import type { AssignDriverRequest } from '../models/assign-driver-request.model';
import type { CreateOrderRequest } from '../models/create-order-request.model';
import type { Order } from '../models/order.model';
import type { OrderStatus } from '../models/order-status.model';

export interface OrderFilters {
  status?: OrderStatus;
  driverId?: string;
}

@Injectable({ providedIn: 'root' })
export class OrdersService extends BaseCrudService<
  Order,
  CreateOrderRequest,
  never
> {
  private readonly httpClient = inject(HttpClient);
  private readonly ordersUrl: string;

  constructor() {
    const ordersUrl = `${inject(API_BASE_URL)}/orders`;
    super(ordersUrl);
    this.ordersUrl = ordersUrl;
  }

  override getAll(filters?: OrderFilters | HttpParams): Observable<Order[]> {
    if (filters instanceof HttpParams) {
      return super.getAll(filters);
    }

    let params = new HttpParams();

    if (filters?.status !== undefined) {
      params = params.set('status', filters.status);
    }

    if (filters?.driverId !== undefined) {
      params = params.set('driverId', filters.driverId);
    }

    return super.getAll(params);
  }

  assignDriver(id: string, request: AssignDriverRequest): Observable<Order> {
    return this.httpClient.put<Order>(
      `${this.ordersUrl}/${encodeURIComponent(id)}/assign`,
      request,
    );
  }
}
