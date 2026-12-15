import { TestBed } from '@angular/core/testing';
import { describe, expect, it, beforeEach } from 'vitest';
import { OrderTableComponent } from './order-table.component';
import type { Order } from '../../models/order.model';

describe('OrderTableComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OrderTableComponent],
    }).compileComponents();
  });

  it('creates the component', () => {
    const fixture = TestBed.createComponent(OrderTableComponent);
    fixture.componentRef.setInput('orders', []);
    fixture.detectChanges();

    expect(fixture.componentInstance).toBeTruthy();
  });

  it('shows an empty message when there are no orders', () => {
    const fixture = TestBed.createComponent(OrderTableComponent);
    fixture.componentRef.setInput('orders', []);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No hay pedidos.');
  });

  it('presents the order fields it receives', () => {
    const order: Order = {
      id: 'order-123',
      customerName: 'Ana Ruiz',
      deliveryAddress: 'Av. Central 123',
      totalAmount: 125.5,
      status: 'Assigned',
      driverId: 'driver-456',
      createdAt: '2025-01-01T10:00:00Z',
    };
    const fixture = TestBed.createComponent(OrderTableComponent);
    fixture.componentRef.setInput('orders', [order]);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain(order.id);
    expect(text).toContain(order.customerName);
    expect(text).toContain(order.deliveryAddress);
    expect(text).toContain(String(order.totalAmount));
    expect(text).toContain(order.status);
  });
});
