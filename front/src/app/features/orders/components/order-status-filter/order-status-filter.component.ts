import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { OrderStatus } from '../../models/order-status.model';

@Component({
  selector: 'app-order-status-filter',
  standalone: true,
  templateUrl: './order-status-filter.component.html',
  styleUrl: './order-status-filter.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OrderStatusFilterComponent {
  readonly selectedStatus = input<OrderStatus | null>(null);
  readonly statusChange = output<OrderStatus | null>();
  readonly availableStatuses: readonly OrderStatus[] = [
    'Pending',
    'Assigned',
    'InTransit',
    'Delivered',
  ];

  onSelectionChange(event: Event): void {
    const select = event.currentTarget;
    if (!(select instanceof HTMLSelectElement)) {
      return;
    }

    if (select.value === '') {
      this.statusChange.emit(null);
      return;
    }

    const selectedStatus = this.availableStatuses.find((status) => status === select.value);
    if (selectedStatus !== undefined) {
      this.statusChange.emit(selectedStatus);
    }
  }
}
