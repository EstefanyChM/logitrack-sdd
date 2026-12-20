import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { API_BASE_URL } from '../../../core/config/api.config';
import type { AssignDriverRequest } from '../models/assign-driver-request.model';
import type { CreateOrderRequest } from '../models/create-order-request.model';
import type { Order } from '../models/order.model';
import { OrdersService } from './orders.service';

const driverId = 'fa85f645-7174-4562-b3fc-2c963f66afa6';

const createRequest: CreateOrderRequest = {
  customerName: 'Juan Perez',
  deliveryAddress: 'Av. Larco 123, Miraflores',
  totalAmount: 150.5,
};

const assignRequest: AssignDriverRequest = { driverId };

const order: Order = {
  id: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
  ...createRequest,
  status: 'Pending',
  driverId: null,
  createdAt: '2026-11-28T18:00:00Z',
};

const assignedOrder: Order = {
  ...order,
  status: 'Assigned',
  driverId,
};

describe('OrdersService', () => {
  let service: OrdersService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: '/api/v1' },
        OrdersService,
      ],
    });

    service = TestBed.inject(OrdersService);
  });

  afterEach(() => {
    try {
      TestBed.inject(HttpTestingController).verify();
    } finally {
      TestBed.resetTestingModule();
    }
  });

  it('creates an order and returns the typed response', () => {
    let response: Order | undefined;

    service.create(createRequest).subscribe((result) => {
      response = result;
    });

    const request = TestBed.inject(HttpTestingController).expectOne('/api/v1/orders');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(createRequest);
    request.flush(order);

    expect(response).toEqual(order);
  });

  it('gets orders without query parameters when no filters are supplied', () => {
    let response: Order[] | undefined;

    service.getAll().subscribe((result) => {
      response = result;
    });

    const request = TestBed.inject(HttpTestingController).expectOne('/api/v1/orders');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.has('status')).toBe(false);
    expect(request.request.params.has('driverId')).toBe(false);
    request.flush([order]);

    expect(response).toEqual([order]);
  });

  it('filters orders by status', () => {
    let response: Order[] | undefined;

    service.getAll({ status: 'Pending' }).subscribe((result) => {
      response = result;
    });

    const request = TestBed.inject(HttpTestingController).expectOne(
      (candidate) => candidate.url === '/api/v1/orders',
    );
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('status')).toBe('Pending');
    expect(request.request.params.has('driverId')).toBe(false);
    request.flush([order]);

    expect(response).toEqual([order]);
  });

  it('filters orders by driver ID', () => {
    let response: Order[] | undefined;

    service.getAll({ driverId }).subscribe((result) => {
      response = result;
    });

    const request = TestBed.inject(HttpTestingController).expectOne(
      (candidate) => candidate.url === '/api/v1/orders',
    );
    expect(request.request.method).toBe('GET');
    expect(request.request.params.has('status')).toBe(false);
    expect(request.request.params.get('driverId')).toBe(driverId);
    request.flush([assignedOrder]);

    expect(response).toEqual([assignedOrder]);
  });

  it('filters orders by status and driver ID', () => {
    let response: Order[] | undefined;

    service.getAll({ status: 'Assigned', driverId }).subscribe((result) => {
      response = result;
    });

    const request = TestBed.inject(HttpTestingController).expectOne(
      (candidate) => candidate.url === '/api/v1/orders',
    );
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('status')).toBe('Assigned');
    expect(request.request.params.get('driverId')).toBe(driverId);
    request.flush([assignedOrder]);

    expect(response).toEqual([assignedOrder]);
  });

  it('assigns a driver and encodes the order ID in the URL', () => {
    const orderId = 'order/with space';
    let response: Order | undefined;

    service.assignDriver(orderId, assignRequest).subscribe((result) => {
      response = result;
    });

    const request = TestBed.inject(HttpTestingController).expectOne(
      '/api/v1/orders/order%2Fwith%20space/assign',
    );
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(assignRequest);
    request.flush(assignedOrder);

    expect(response).toEqual(assignedOrder);
  });
});
