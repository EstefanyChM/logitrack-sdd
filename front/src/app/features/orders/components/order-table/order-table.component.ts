import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { DriverSelectorComponent } from '../driver-selector/driver-selector.component';
import type { Driver } from '../../models/driver.model';
import type { Order } from '../../models/order.model';

@Component({
  imports: [DriverSelectorComponent],
  selector: 'app-order-table',
  standalone: true,
  templateUrl: './order-table.component.html',
  styleUrl: './order-table.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OrderTableComponent {
  readonly orders = input.required<readonly Order[]>();
  readonly drivers = input<readonly Driver[]>([]);
  readonly driverSelected = output<{ orderId: string; driverId: string }>();

  onDriverSelected(orderId: string, driverId: string): void {
    this.driverSelected.emit({ orderId, driverId });
  }
}
