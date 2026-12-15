import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, EMPTY, map, of, startWith, Subject, switchMap, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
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
  private readonly orderQueries = new Subject<OrderStatus | null>();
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
  readonly operationError = signal(false);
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
    this.operationError.set(false);
    this.ordersService
      .create(request)
      .pipe(
        tap(() => {
          this.selectedStatus.set(null);
          this.orderQueries.next(null);
        }),
        catchError(() => {
          this.operationError.set(true);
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

    this.operationError.set(false);
    this.ordersService
      .assignDriver(selection.orderId, { driverId: selection.driverId })
      .pipe(
        tap(() => this.orderQueries.next(this.selectedStatus())),
        catchError(() => {
          this.operationError.set(true);
          return EMPTY;
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }
}
