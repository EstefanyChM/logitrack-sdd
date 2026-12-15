import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of } from 'rxjs';
import { OrdersService } from '../data-access/orders.service';
import type { Order } from '../models/order.model';

type OrdersPageState =
  | { status: 'loading' }
  | { status: 'empty' }
  | { status: 'success'; orders: readonly Order[] }
  | { status: 'error' };

const initialState: OrdersPageState = { status: 'loading' };

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-orders-page',
  standalone: true,
  styleUrl: './orders.page.scss',
  templateUrl: './orders.page.html',
})
export class OrdersPage {
  private readonly ordersService = inject(OrdersService);
  private readonly state = toSignal(
    this.ordersService.getAll().pipe(
      map(
        (orders): OrdersPageState =>
          orders.length === 0 ? { status: 'empty' } : { status: 'success', orders },
      ),
      catchError(() => of<OrdersPageState>({ status: 'error' })),
    ),
    { initialValue: initialState },
  );

  readonly viewState = computed(() => this.state().status);
  readonly orders = computed<readonly Order[]>(() => {
    const state = this.state();
    return state.status === 'success' ? state.orders : [];
  });
}
