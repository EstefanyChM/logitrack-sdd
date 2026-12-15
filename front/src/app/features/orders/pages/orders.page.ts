import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, EMPTY, map, of, startWith, Subject, switchMap, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import type { ApiError, ApiValidationErrors } from '../../../core/http/api-error.model';
import { NotificationService } from '../../../core/notifications/notification.service';
import { CreateOrderFormComponent } from '../components/create-order-form/create-order-form.component';
import { OrderStatusFilterComponent } from '../components/order-status-filter/order-status-filter.component';
import { OrderTableComponent } from '../components/order-table/order-table.component';
import { DriversService } from '../data-access/drivers.service';
import { OrdersService } from '../data-access/orders.service';
import type { CreateOrderRequest } from '../models/create-order-request.model';
import type { Driver } from '../models/driver.model';
import type { Order } from '../models/order.model';
import type { OrderStatus } from '../models/order-status.model';

type OrdersPageState =
  | { status: 'loading' }
  | { status: 'empty' }
  | { status: 'success'; orders: readonly Order[] }
  | { status: 'error' };

type DriversPageState =
  | { status: 'loading' }
  | { status: 'success'; drivers: readonly Driver[] }
  | { status: 'error' };

const initialState: OrdersPageState = { status: 'loading' };
const initialDriversState: DriversPageState = { status: 'loading' };

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CreateOrderFormComponent, OrderStatusFilterComponent, OrderTableComponent],
  selector: 'app-orders-page',
  standalone: true,
  styleUrl: './orders.page.scss',
  templateUrl: './orders.page.html',
})
export class OrdersPage {
  private readonly destroyRef = inject(DestroyRef);
  private readonly ordersService = inject(OrdersService);
  private readonly driversService = inject(DriversService);
  private readonly notificationService = inject(NotificationService);
  private readonly orderQueries = new Subject<OrderStatus | null>();
  private readonly createValidationErrorsState = signal<ApiValidationErrors | null>(null);
  private readonly state = toSignal(
    this.orderQueries.pipe(
      startWith(null),
      switchMap((status) =>
        (status === null ? this.ordersService.getAll() : this.ordersService.getAll({ status })).pipe(
          map(
            (orders): OrdersPageState =>
              orders.length === 0 ? { status: 'empty' } : { status: 'success', orders },
          ),
          startWith(initialState),
          catchError(() => of<OrdersPageState>({ status: 'error' })),
        ),
      ),
    ),
    { initialValue: initialState },
  );
  private readonly driversState = toSignal(
    this.driversService.getAll(true).pipe(
      map((drivers): DriversPageState => ({ status: 'success', drivers })),
      startWith(initialDriversState),
      catchError(() => of<DriversPageState>({ status: 'error' })),
    ),
    { initialValue: initialDriversState },
  );

  readonly viewState = computed(() => this.state().status);
  readonly selectedStatus = signal<OrderStatus | null>(null);
  readonly createValidationErrors = this.createValidationErrorsState.asReadonly();
  readonly notifications = this.notificationService.notifications;
  readonly driverLoadError = computed(() => this.driversState().status === 'error');
  readonly drivers = computed<readonly Driver[]>(() => {
    const state = this.driversState();
    return state.status === 'success' ? state.drivers : [];
  });
  readonly orders = computed<readonly Order[]>(() => {
    const state = this.state();
    return state.status === 'success' ? state.orders : [];
  });

  onStatusChange(status: OrderStatus | null): void {
    if (this.selectedStatus() === status) {
      return;
    }

    this.selectedStatus.set(status);
    this.orderQueries.next(status);
  }

  onCreateOrder(request: CreateOrderRequest): void {
    this.createValidationErrorsState.set(null);
    this.ordersService
      .create(request)
      .pipe(
        tap(() => {
          this.notificationService.add('success', 'Pedido creado correctamente.');
          this.selectedStatus.set(null);
          this.orderQueries.next(null);
        }),
        catchError((error: unknown) => {
          if (isApiError(error) && error.code === 'validation.failed') {
            this.createValidationErrorsState.set(error.errors);
          }

          this.notificationService.add('error', 'No se pudo crear el pedido.');
          return EMPTY;
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  onDriverSelected(selection: { orderId: string; driverId: string }): void {
    if (this.driversState().status !== 'success') {
      return;
    }

    this.ordersService
      .assignDriver(selection.orderId, { driverId: selection.driverId })
      .pipe(
        tap(() => {
          this.notificationService.add('success', 'Conductor asignado correctamente.');
          this.orderQueries.next(this.selectedStatus());
        }),
        catchError(() => {
          this.notificationService.add('error', 'No se pudo asignar el conductor.');
          return EMPTY;
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  onCreateServerErrorCleared(field: keyof CreateOrderRequest): void {
    const currentErrors = this.createValidationErrorsState();
    if (currentErrors === null || !(field in currentErrors)) {
      return;
    }

    const remainingErrors = Object.fromEntries(
      Object.entries(currentErrors).filter(([errorField]) => errorField !== field),
    );
    this.createValidationErrorsState.set(
      Object.keys(remainingErrors).length > 0 ? remainingErrors : null,
    );
  }

  dismissNotification(id: number): void {
    this.notificationService.dismiss(id);
  }
}

function isApiError(value: unknown): value is ApiError {
  if (!isRecord(value)) {
    return false;
  }

  return (
    isNullableString(value['type']) &&
    isNullableString(value['title']) &&
    typeof value['status'] === 'number' &&
    Number.isFinite(value['status']) &&
    isNullableString(value['detail']) &&
    isNullableString(value['instance']) &&
    isNullableString(value['code']) &&
    (value['errors'] === null || isApiValidationErrors(value['errors'])) &&
    typeof value['message'] === 'string' &&
    'body' in value
  );
}

function isApiValidationErrors(value: unknown): value is ApiValidationErrors {
  if (!isRecord(value)) {
    return false;
  }

  return Object.values(value).every(
    (messages) =>
      Array.isArray(messages) &&
      messages.every((message: unknown) => typeof message === 'string'),
  );
}

function isRecord(value: unknown): value is Record<string, unknown> {
  if (typeof value !== 'object' || value === null || Array.isArray(value)) {
    return false;
  }

  const prototype = Object.getPrototypeOf(value);
  return prototype === Object.prototype || prototype === null;
}

function isNullableString(value: unknown): value is string | null {
  return value === null || typeof value === 'string';
}
