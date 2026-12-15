import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Observable, Subject } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { Order } from '../models/order.model';
import { OrdersService } from '../data-access/orders.service';
import { OrdersPage } from './orders.page';

const order: Order = {
  id: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
  customerName: 'Juan Perez',
  deliveryAddress: 'Av. Larco 123, Miraflores',
  totalAmount: 150.5,
  status: 'Pending',
  driverId: null,
  createdAt: '2026-11-28T18:00:00Z',
};

describe('OrdersPage', () => {
  afterEach(() => TestBed.resetTestingModule());

  it('starts the orders request when the page is created', () => {
    const response = new Subject<Order[]>();
    const { getAll } = createPage(response.asObservable());

    expect(getAll).toHaveBeenCalledOnce();
  });

  it('shows loading while the orders request is pending', () => {
    const response = new Subject<Order[]>();
    const { fixture } = createPage(response.asObservable());

    expect(pageText(fixture)).toContain('Cargando pedidos...');
    expect(fixture.nativeElement.querySelector('[role="status"]')).not.toBeNull();
  });

  it('shows the empty state when the request returns no orders', () => {
    const response = new Subject<Order[]>();
    const { fixture } = createPage(response.asObservable());

    response.next([]);
    response.complete();
    fixture.detectChanges();

    expect(pageText(fixture)).toContain('No hay pedidos.');
    expect(pageText(fixture)).not.toContain('Cargando pedidos...');
    expect(fixture.nativeElement.querySelector('li')).toBeNull();
  });

  it('shows received order details in the success state', () => {
    const response = new Subject<Order[]>();
    const { fixture } = createPage(response.asObservable());

    response.next([order]);
    response.complete();
    fixture.detectChanges();

    const text = pageText(fixture);
    expect(text).toContain(order.id);
    expect(text).toContain(order.customerName);
    expect(text).toContain(order.deliveryAddress);
    expect(text).toContain(String(order.totalAmount));
    expect(text).toContain(order.status);
    expect(fixture.nativeElement.querySelector('[role="status"]')).toBeNull();
    expect(fixture.nativeElement.querySelector('[role="alert"]')).toBeNull();
  });

  it('shows the error state and leaves loading when the request fails', () => {
    const response = new Subject<Order[]>();
    const { fixture } = createPage(response.asObservable());

    response.error(new Error('Request failed'));
    fixture.detectChanges();

    expect(pageText(fixture)).toContain('No se pudieron cargar los pedidos.');
    expect(pageText(fixture)).not.toContain('Cargando pedidos...');
    expect(fixture.nativeElement.querySelector('[role="alert"]')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('[role="status"]')).toBeNull();
  });

  it('does not show previously emitted orders after the request fails', () => {
    const response = new Subject<Order[]>();
    const { fixture } = createPage(response.asObservable());

    response.next([order]);
    fixture.detectChanges();
    expect(pageText(fixture)).toContain(order.customerName);

    response.error(new Error('Request failed'));
    fixture.detectChanges();

    expect(pageText(fixture)).toContain('No se pudieron cargar los pedidos.');
    expect(pageText(fixture)).not.toContain(order.customerName);
    expect(pageText(fixture)).not.toContain(order.id);
    expect(fixture.nativeElement.querySelector('li')).toBeNull();
  });
});

function createPage(response: Observable<Order[]>) {
  const getAll = vi.fn(() => response);
  TestBed.configureTestingModule({
    imports: [OrdersPage],
    providers: [{ provide: OrdersService, useValue: { getAll } }],
  });

  const fixture = TestBed.createComponent(OrdersPage);
  fixture.detectChanges();
  return { fixture, getAll };
}

function pageText(fixture: ComponentFixture<OrdersPage>): string {
  return (fixture.nativeElement as HTMLElement).textContent ?? '';
}
