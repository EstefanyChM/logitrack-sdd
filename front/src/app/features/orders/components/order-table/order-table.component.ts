import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { Order } from '../../models/order.model';

@Component({
  selector: 'app-order-table',
  standalone: true,
  templateUrl: './order-table.component.html',
  styleUrl: './order-table.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OrderTableComponent {
  readonly orders = input.required<readonly Order[]>();
}
