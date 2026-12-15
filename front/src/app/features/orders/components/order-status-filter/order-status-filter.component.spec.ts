import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { OrderStatusFilterComponent } from './order-status-filter.component';
import type { OrderStatus } from '../../models/order-status.model';

describe('OrderStatusFilterComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OrderStatusFilterComponent],
    }).compileComponents();
  });

  it('creates the component and offers all model statuses and the all option', () => {
    const fixture = TestBed.createComponent(OrderStatusFilterComponent);
    fixture.detectChanges();

    const options = Array.from(
      fixture.nativeElement.querySelectorAll('option'),
      (option: HTMLOptionElement) => option.textContent?.trim(),
    );

    expect(fixture.componentInstance).toBeTruthy();
    expect(options).toEqual(['Todos', 'Pending', 'Assigned', 'InTransit', 'Delivered']);
  });

  it('reflects the selected status input', () => {
    const fixture = TestBed.createComponent(OrderStatusFilterComponent);
    fixture.componentRef.setInput('selectedStatus', 'Assigned');
    fixture.detectChanges();

    const select = fixture.nativeElement.querySelector('select') as HTMLSelectElement;
    expect(select.value).toBe('Assigned');
  });

  it('emits a selected status and emits null for the all option', () => {
    const fixture = TestBed.createComponent(OrderStatusFilterComponent);
    fixture.detectChanges();
    const emitted: (OrderStatus | null)[] = [];
    fixture.componentInstance.statusChange.subscribe((status) => emitted.push(status));
    const select = fixture.nativeElement.querySelector('select') as HTMLSelectElement;

    select.value = 'InTransit';
    select.dispatchEvent(new Event('change'));
    select.value = '';
    select.dispatchEvent(new Event('change'));

    expect(emitted).toEqual(['InTransit', null]);
  });
});
