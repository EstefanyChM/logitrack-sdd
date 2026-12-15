import { TestBed } from '@angular/core/testing';
import type { ComponentFixture } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { CreateOrderFormComponent } from './create-order-form.component';
import type { CreateOrderRequest } from '../../models/create-order-request.model';

describe('CreateOrderFormComponent', () => {
  let fixture: ComponentFixture<CreateOrderFormComponent>;
  let emitted: CreateOrderRequest[];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CreateOrderFormComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(CreateOrderFormComponent);
    emitted = [];
    fixture.componentInstance.createOrder.subscribe((request) => emitted.push(request));
    fixture.detectChanges();
  });

  it('creates a form with the requested fields', () => {
    expect(fixture.nativeElement.querySelector('#customer-name')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('#delivery-address')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('#total-amount')).not.toBeNull();
  });

  it('does not emit when required text fields are blank or whitespace', () => {
    enterValue('#customer-name', '   ');
    enterValue('#delivery-address', '');
    enterValue('#total-amount', '25');
    submitForm();

    expect(emitted).toEqual([]);
    expect(fixture.nativeElement.textContent).toContain('El nombre del cliente es obligatorio.');
    expect(fixture.nativeElement.textContent).toContain('La dirección de entrega es obligatoria.');
  });

  it('rejects text fields longer than their limits', () => {
    enterValue('#customer-name', 'C'.repeat(121));
    enterValue('#delivery-address', 'D'.repeat(251));
    enterValue('#total-amount', '25');
    submitForm();

    expect(emitted).toEqual([]);
    expect(fixture.nativeElement.textContent).toContain('El nombre no puede superar los 120 caracteres.');
    expect(fixture.nativeElement.textContent).toContain('La dirección no puede superar los 250 caracteres.');
  });

  it.each(['0', '10000000', '12.345'])('rejects invalid amount %s', (amount) => {
    enterValue('#customer-name', 'Ana Ruiz');
    enterValue('#delivery-address', 'Av. Central 123');
    enterValue('#total-amount', amount);
    submitForm();

    expect(emitted).toEqual([]);
  });

  it('emits the typed request for valid values, including the upper amount boundary', () => {
    enterValue('#customer-name', 'Ana Ruiz');
    enterValue('#delivery-address', 'Av. Central 123');
    enterValue('#total-amount', '9999999.99');
    submitForm();

    expect(emitted).toEqual([
      {
        customerName: 'Ana Ruiz',
        deliveryAddress: 'Av. Central 123',
        totalAmount: 9_999_999.99,
      },
    ]);
  });

  function enterValue(selector: string, value: string): void {
    const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(selector);
    if (input === null) {
      throw new Error(`Form input not found: ${selector}`);
    }

    input.value = value;
    input.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
  }

  function submitForm(): void {
    const form = fixture.nativeElement.querySelector('form');
    if (form === null) {
      throw new Error('Form element not found.');
    }

    form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    fixture.detectChanges();
  }
});
