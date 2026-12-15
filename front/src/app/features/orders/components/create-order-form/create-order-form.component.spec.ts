import { TestBed } from '@angular/core/testing';
import type { ComponentFixture } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import type { ApiValidationErrors } from '../../../../core/http/api-error.model';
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

  it('shows all server messages under their matching fields accessibly', () => {
    const errors: ApiValidationErrors = {
      customerName: ['Nombre duplicado.', 'Use otro nombre.'],
      deliveryAddress: ['Dirección no disponible.'],
    };
    fixture.componentRef.setInput('serverErrors', errors);
    fixture.detectChanges();

    const customerName = fixture.nativeElement.querySelector(
      '#customer-name',
    ) as HTMLInputElement;
    const customerError = fixture.nativeElement.querySelector('#customer-name-error');
    const deliveryError = fixture.nativeElement.querySelector('#delivery-address-error');

    expect(customerError.textContent).toContain('Nombre duplicado.');
    expect(customerError.textContent).toContain('Use otro nombre.');
    expect(deliveryError.textContent).toContain('Dirección no disponible.');
    expect(fixture.nativeElement.querySelector('#total-amount-error')).toBeNull();
    expect(customerName.getAttribute('aria-invalid')).toBe('true');
    expect(customerName.getAttribute('aria-describedby')).toBe('customer-name-error');
  });

  it('emits the edited field so its server errors can be cleared independently', () => {
    const errors: ApiValidationErrors = {
      customerName: ['Nombre inválido.'],
      deliveryAddress: ['Dirección inválida.'],
    };
    fixture.componentRef.setInput('serverErrors', errors);
    fixture.detectChanges();
    const clearedFields: (keyof CreateOrderRequest)[] = [];
    fixture.componentInstance.serverErrorCleared.subscribe((field) => clearedFields.push(field));

    enterValue('#customer-name', 'Nuevo nombre');

    expect(clearedFields).toEqual(['customerName']);

    fixture.componentRef.setInput('serverErrors', {
      deliveryAddress: errors['deliveryAddress'],
    } satisfies ApiValidationErrors);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#customer-name-error')).toBeNull();
    expect(fixture.nativeElement.querySelector('#delivery-address-error').textContent).toContain(
      'Dirección inválida.',
    );
  });

  it('does not let server errors change local validation or submit an invalid form', () => {
    fixture.componentRef.setInput('serverErrors', {
      customerName: ['El servidor rechazó el nombre.'],
      totalAmount: ['El servidor rechazó el monto.'],
    } satisfies ApiValidationErrors);
    fixture.detectChanges();

    submitForm();

    expect(fixture.componentInstance.form.invalid).toBe(true);
    expect(emitted).toEqual([]);
    expect(fixture.nativeElement.textContent).toContain('El nombre del cliente es obligatorio.');
    expect(fixture.nativeElement.textContent).toContain('El servidor rechazó el nombre.');
    expect(fixture.nativeElement.textContent).toContain('El servidor rechazó el monto.');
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
