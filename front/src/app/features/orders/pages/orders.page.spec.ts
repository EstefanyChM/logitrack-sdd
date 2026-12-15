import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Observable, of, Subject, throwError } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ApiError, ApiValidationErrors } from '../../../core/http/api-error.model';
import { NotificationService } from '../../../core/notifications/notification.service';
import { DriversService } from '../data-access/drivers.service';
import { OrdersService } from '../data-access/orders.service';
import type { AssignDriverRequest } from '../models/assign-driver-request.model';
import type { CreateOrderRequest } from '../models/create-order-request.model';
import type { Driver } from '../models/driver.model';
import type { Order } from '../models/order.model';
import type { OrderStatus } from '../models/order-status.model';
import { CreateOrderFormComponent } from '../components/create-order-form/create-order-form.component';
import { OrdersPage } from './orders.page';

const firstDriverId = 'driver-1';
const secondDriverId = 'driver-2';
const drivers: Driver[] = [
  { id: firstDriverId, fullName: 'Ana Ruiz', isActive: true },
  { id: secondDriverId, fullName: 'Luis Soto', isActive: true },
];

const order: Order = {
  id: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
  customerName: 'Juan Perez',
  deliveryAddress: 'Av. Larco 123, Miraflores',
  totalAmount: 150.5,
  status: 'Pending',
  driverId: null,
  createdAt: '2026-11-28T18:00:00Z',
};

interface PageOptions {
  getAll?: () => Observable<Order[]>;
  getDrivers?: (active?: boolean) => Observable<Driver[]>;
  create?: (request: CreateOrderRequest) => Observable<Order>;
  assignDriver?: (id: string, request: AssignDriverRequest) => Observable<Order>;
  orders?: Order[];
  drivers?: Driver[];
}

describe('OrdersPage', () => {
  afterEach(() => TestBed.resetTestingModule());

  it('starts order loading and requests active drivers', () => {
    const response = new Subject<Order[]>();
    const { fixture, getAll, getDrivers } = createPage({
      getAll: () => response.asObservable(),
    });

    expect(getAll).toHaveBeenCalledOnce();
    expect(getAll).toHaveBeenCalledWith();
    expect(getDrivers).toHaveBeenCalledExactlyOnceWith(true);
    expect(pageText(fixture)).toContain('Cargando pedidos...');
  });

  it('shows the empty state when the server returns no orders', () => {
    const { fixture } = createPage({ orders: [] });

    expect(pageText(fixture)).toContain('No hay pedidos.');
    expect(fixture.nativeElement.querySelector('app-order-table')).toBeNull();
  });

  it('shows the error state and removes loading when the list request fails', () => {
    const response = new Subject<Order[]>();
    const { fixture } = createPage({ getAll: () => response.asObservable() });

    response.error(new Error('Request failed'));
    fixture.detectChanges();

    expect(pageText(fixture)).toContain('No se pudieron cargar los pedidos.');
    expect(pageText(fixture)).not.toContain('Cargando pedidos...');
    expect(fixture.nativeElement.querySelector('[role="alert"]')).not.toBeNull();
  });

  it('renders the backend statuses unchanged in the Dumb table', () => {
    const statuses: OrderStatus[] = ['Pending', 'Assigned', 'InTransit', 'Delivered'];
    const receivedOrders = statuses.map((status, index) => ({
      ...order,
      id: `order-${index}`,
      status,
    }));
    const { fixture } = createPage({ orders: receivedOrders });

    const rows = Array.from(
      fixture.nativeElement.querySelectorAll('tbody tr'),
      (rowElement: HTMLTableRowElement) => rowElement.cells[4]?.textContent?.trim(),
    );

    expect(rows).toEqual(statuses);
  });

  it('shows a selector only for Pending and Assigned orders', () => {
    const receivedOrders: Order[] = [
      { ...order, id: 'pending', status: 'Pending' },
      { ...order, id: 'assigned', status: 'Assigned', driverId: firstDriverId },
      { ...order, id: 'in-transit', status: 'InTransit', driverId: firstDriverId },
      { ...order, id: 'delivered', status: 'Delivered', driverId: firstDriverId },
    ];
    const { fixture } = createPage({ orders: receivedOrders });

    const selectors = fixture.nativeElement.querySelectorAll('app-driver-selector');
    const driverSelects = fixture.nativeElement.querySelectorAll('app-driver-selector select');

    expect(selectors).toHaveLength(2);
    expect(driverSelects).toHaveLength(2);
    expect((driverSelects[0] as HTMLSelectElement).id).toBe('driver-pending');
    expect((driverSelects[1] as HTMLSelectElement).id).toBe('driver-assigned');
  });

  it('provides the successfully loaded active drivers to each selector', () => {
    const { fixture } = createPage({
      orders: [{ ...order, status: 'Assigned' }],
    });

    const select = fixture.nativeElement.querySelector(
      'app-driver-selector select',
    ) as HTMLSelectElement;
    const options = Array.from(select.options, (option) => option.textContent?.trim());

    expect(options).toEqual(['Selecciona un conductor', 'Ana Ruiz', 'Luis Soto']);
  });

  it.each(['Pending', 'Assigned', 'InTransit', 'Delivered'] as const)(
    'queries the API for status %s',
    (status) => {
      const { fixture, getAll } = createPage();
      const filter = fixture.nativeElement.querySelector('#order-status') as HTMLSelectElement;

      filter.value = status;
      filter.dispatchEvent(new Event('change'));
      fixture.detectChanges();

      expect(getAll).toHaveBeenNthCalledWith(2, { status });
      expect(fixture.componentInstance.selectedStatus()).toBe(status);
    },
  );

  it('queries the API without a status when Todos is selected', () => {
    const { fixture, getAll } = createPage();
    const filter = fixture.nativeElement.querySelector('#order-status') as HTMLSelectElement;
    filter.value = 'Assigned';
    filter.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    filter.value = '';
    filter.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    expect(getAll).toHaveBeenNthCalledWith(2, { status: 'Assigned' });
    expect(getAll).toHaveBeenNthCalledWith(3);
    expect(fixture.componentInstance.selectedStatus()).toBeNull();
  });

  it('does not request the same filter more than once', () => {
    const { fixture, getAll } = createPage();
    const filter = fixture.nativeElement.querySelector('#order-status') as HTMLSelectElement;
    filter.value = 'Assigned';
    filter.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    filter.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    expect(getAll).toHaveBeenCalledTimes(2);
  });

  it('creates an order using the form request and reloads the unfiltered list', () => {
    const createResponse = new Subject<Order>();
    const createdOrder: Order = {
      ...order,
      id: 'created-order',
      customerName: 'Maria Lopez',
    };
    let listRequest = 0;
    const getAll = vi.fn(() =>
      of(listRequest++ === 0 ? [order] : [createdOrder]),
    );
    const create = vi.fn(() => createResponse.asObservable());
    const { fixture, notificationService } = createPage({ getAll, create });
    const filter = fixture.nativeElement.querySelector('#order-status') as HTMLSelectElement;
    filter.value = 'Assigned';
    filter.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    const formComponent = fixture.debugElement.query(
      By.directive(CreateOrderFormComponent),
    ).componentInstance as CreateOrderFormComponent;
    const request: CreateOrderRequest = {
      customerName: 'Maria Lopez',
      deliveryAddress: 'Av. Central 123',
      totalAmount: 95.25,
    };
    formComponent.form.setValue(request);
    fixture.detectChanges();
    const form = fixture.nativeElement.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    fixture.detectChanges();

    expect(create).toHaveBeenCalledExactlyOnceWith(request);
    expect(getAll).toHaveBeenCalledTimes(2);

    createResponse.next(createdOrder);
    createResponse.complete();
    fixture.detectChanges();

    expect(getAll).toHaveBeenNthCalledWith(3);
    expect(fixture.componentInstance.selectedStatus()).toBeNull();
    expect(pageText(fixture)).toContain(createdOrder.customerName);
    expect(pageText(fixture)).toContain(createdOrder.status);
    expect(notificationService.notifications()).toHaveLength(1);
    expect(notificationService.notifications()[0]).toMatchObject({
      type: 'success',
      message: 'Pedido creado correctamente.',
    });
    expect(fixture.nativeElement.querySelector('[role="status"]').textContent).toContain(
      'Pedido creado correctamente.',
    );
  });

  it('shows validation errors under their fields and sends one generic error notification', () => {
    const validationErrors: ApiValidationErrors = {
      customerName: ['El nombre ya existe.', 'Use otro nombre.'],
      deliveryAddress: ['La dirección no es válida.'],
    };
    const error = apiError({
      code: 'validation.failed',
      errors: validationErrors,
      detail: 'Sensitive validation detail',
    });
    const { fixture, notificationService } = createPage({
      create: () => throwError(() => error),
    });
    const formComponent = fixture.debugElement.query(
      By.directive(CreateOrderFormComponent),
    ).componentInstance as CreateOrderFormComponent;
    formComponent.form.setValue({
      customerName: 'Maria Lopez',
      deliveryAddress: 'Av. Central 123',
      totalAmount: 95.25,
    });
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();

    const customerError = fixture.nativeElement.querySelector('#customer-name-error');
    const addressError = fixture.nativeElement.querySelector('#delivery-address-error');
    expect(customerError.textContent).toContain('El nombre ya existe.');
    expect(customerError.textContent).toContain('Use otro nombre.');
    expect(addressError.textContent).toContain('La dirección no es válida.');
    expect(fixture.nativeElement.querySelector('#total-amount-error')).toBeNull();
    expect(notificationService.notifications()).toHaveLength(1);
    expect(notificationService.notifications()[0]).toMatchObject({
      type: 'error',
      message: 'No se pudo crear el pedido.',
    });
    expect(pageText(fixture)).not.toContain('Sensitive validation detail');

    const customerName = fixture.nativeElement.querySelector(
      '#customer-name',
    ) as HTMLInputElement;
    customerName.value = 'Nombre corregido';
    customerName.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#customer-name-error')).toBeNull();
    expect(fixture.nativeElement.querySelector('#delivery-address-error').textContent).toContain(
      'La dirección no es válida.',
    );
  });

  it('keeps the original status until the assignment response is reflected by the API list', () => {
    const assignmentResponse = new Subject<Order>();
    const assignedOrder: Order = {
      ...order,
      status: 'Assigned',
      driverId: secondDriverId,
    };
    let listRequest = 0;
    const getAll = vi.fn(() =>
      of(listRequest++ === 0 ? [order] : [assignedOrder]),
    );
    const assignDriver = vi.fn(() => assignmentResponse.asObservable());
    const { fixture, notificationService } = createPage({ getAll, assignDriver });
    const driverSelect = fixture.nativeElement.querySelector(
      'app-driver-selector select',
    ) as HTMLSelectElement;

    driverSelect.value = secondDriverId;
    driverSelect.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    expect(assignDriver).toHaveBeenCalledExactlyOnceWith(order.id, {
      driverId: secondDriverId,
    });
    expect(pageText(fixture)).toContain('Pending');
    expect(getAll).toHaveBeenCalledOnce();

    assignmentResponse.next(assignedOrder);
    assignmentResponse.complete();
    fixture.detectChanges();

    expect(getAll).toHaveBeenCalledTimes(2);
    expect(pageText(fixture)).toContain('Assigned');
    expect(pageText(fixture)).not.toContain('Estado: Pending');
    expect(notificationService.notifications()).toHaveLength(1);
    expect(notificationService.notifications()[0]).toMatchObject({
      type: 'success',
      message: 'Conductor asignado correctamente.',
    });
  });

  it('allows reassignment and presents the driver from the refreshed server response', () => {
    const assignmentResponse = new Subject<Order>();
    const existingOrder: Order = {
      ...order,
      status: 'Assigned',
      driverId: firstDriverId,
    };
    const reassignedOrder: Order = {
      ...existingOrder,
      driverId: secondDriverId,
    };
    let listRequest = 0;
    const getAll = vi.fn(() =>
      of(listRequest++ === 0 ? [existingOrder] : [reassignedOrder]),
    );
    const assignDriver = vi.fn(() => assignmentResponse.asObservable());
    const { fixture, notificationService } = createPage({ getAll, assignDriver });
    const driverSelect = fixture.nativeElement.querySelector(
      'app-driver-selector select',
    ) as HTMLSelectElement;

    driverSelect.value = secondDriverId;
    driverSelect.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    expect(assignDriver).toHaveBeenCalledExactlyOnceWith(existingOrder.id, {
      driverId: secondDriverId,
    });
    expect(getAll).toHaveBeenCalledOnce();

    assignmentResponse.next(reassignedOrder);
    assignmentResponse.complete();
    fixture.detectChanges();

    expect(getAll).toHaveBeenCalledTimes(2);
    expect(
      (fixture.nativeElement.querySelector('app-driver-selector select') as HTMLSelectElement)
        .value,
    ).toBe(secondDriverId);
    expect(notificationService.notifications()).toHaveLength(1);
    expect(notificationService.notifications()[0]).toMatchObject({
      type: 'success',
      message: 'Conductor asignado correctamente.',
    });
  });

  it('does not assign when the active driver list fails to load', () => {
    const assignDriver = vi.fn(() => of(order));
    const { fixture } = createPage({
      getDrivers: () => throwError(() => new Error('Drivers request failed')),
      assignDriver,
    });

    expect(pageText(fixture)).toContain('No se pudieron cargar los conductores.');
    expect(pageText(fixture)).toContain(order.customerName);
    fixture.componentInstance.onDriverSelected({
      orderId: order.id,
      driverId: firstDriverId,
    });

    expect(assignDriver).not.toHaveBeenCalled();
  });

  it('handles unexpected create failures with a generic notification and preserves the list', () => {
    const { fixture, notificationService } = createPage({
      create: () => throwError(() => new Error('Sensitive database detail')),
    });
    const formComponent = fixture.debugElement.query(
      By.directive(CreateOrderFormComponent),
    ).componentInstance as CreateOrderFormComponent;
    formComponent.form.setValue({
      customerName: 'Maria Lopez',
      deliveryAddress: 'Av. Central 123',
      totalAmount: 95.25,
    });
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();

    expect(pageText(fixture)).toContain('No se pudo crear el pedido.');
    expect(pageText(fixture)).toContain(order.customerName);
    expect(pageText(fixture)).not.toContain('Sensitive database detail');
    expect(notificationService.notifications()).toHaveLength(1);
    expect(notificationService.notifications()[0]).toMatchObject({ type: 'error' });
  });

  it('handles assignment failures with one generic notification and preserves the order', () => {
    const { fixture, notificationService } = createPage({
      assignDriver: () => throwError(() => new Error('Sensitive database detail')),
    });
    const driverSelect = fixture.nativeElement.querySelector(
      'app-driver-selector select',
    ) as HTMLSelectElement;

    driverSelect.value = firstDriverId;
    driverSelect.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    expect(pageText(fixture)).toContain('No se pudo asignar el conductor.');
    expect(pageText(fixture)).toContain('Pending');
    expect(pageText(fixture)).not.toContain('Sensitive database detail');
    expect(notificationService.notifications()).toHaveLength(1);
    expect(notificationService.notifications()[0]).toMatchObject({
      type: 'error',
      message: 'No se pudo asignar el conductor.',
    });
  });

  it('presents all notification types accessibly and dismisses notifications through the service', () => {
    const { fixture, notificationService } = createPage();
    const successId = notificationService.add('success', 'Saved.');
    const errorId = notificationService.add('error', 'Failed.');
    const infoId = notificationService.add('info', 'Working.');
    const dismiss = vi.spyOn(notificationService, 'dismiss');
    fixture.detectChanges();

    const notifications = Array.from(
      fixture.nativeElement.querySelectorAll('.notification'),
    ) as HTMLElement[];
    expect(notifications).toHaveLength(3);
    expect(notifications.map((element) => element.getAttribute('role'))).toEqual([
      'status',
      'alert',
      'status',
    ]);
    expect(notifications[0]?.classList.contains('notification-success')).toBe(true);
    expect(notifications[1]?.classList.contains('notification-error')).toBe(true);
    expect(notifications[2]?.classList.contains('notification-info')).toBe(true);

    const closeButton = notifications[1]?.querySelector('button');
    if (closeButton === null || closeButton === undefined) {
      throw new Error('Notification close button not found.');
    }
    closeButton.click();
    fixture.detectChanges();

    expect(dismiss).toHaveBeenCalledExactlyOnceWith(errorId);
    expect(notificationService.notifications().map(({ id }) => id)).toEqual([
      successId,
      infoId,
    ]);
  });
});

function createPage(options: PageOptions = {}) {
  const initialOrders = options.orders ?? [order];
  const initialDrivers = options.drivers ?? drivers;
  const getAll = vi.fn(options.getAll ?? (() => of([...initialOrders])));
  const getDrivers = vi.fn(options.getDrivers ?? (() => of([...initialDrivers])));
  const create = vi.fn(
    options.create ??
      ((request: CreateOrderRequest) => of({ ...order, ...request })),
  );
  const assignDriver = vi.fn(
    options.assignDriver ??
      ((_id: string, request: AssignDriverRequest) =>
        of({ ...order, status: 'Assigned' as const, driverId: request.driverId })),
  );

  TestBed.configureTestingModule({
    imports: [OrdersPage],
    providers: [
      { provide: OrdersService, useValue: { getAll, create, assignDriver } },
      { provide: DriversService, useValue: { getAll: getDrivers } },
    ],
  });

  const fixture = TestBed.createComponent(OrdersPage);
  fixture.detectChanges();
  const notificationService = TestBed.inject(NotificationService);
  return { fixture, getAll, getDrivers, create, assignDriver, notificationService };
}

function pageText(fixture: ComponentFixture<OrdersPage>): string {
  return (fixture.nativeElement as HTMLElement).textContent ?? '';
}

function apiError(overrides: Partial<ApiError>): ApiError {
  return {
    type: null,
    title: 'Bad Request',
    status: 400,
    detail: null,
    instance: null,
    code: null,
    errors: null,
    message: 'HTTP request failed',
    body: null,
    ...overrides,
  };
}
