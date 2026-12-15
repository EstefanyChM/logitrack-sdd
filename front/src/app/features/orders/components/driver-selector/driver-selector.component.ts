import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { Driver } from '../../models/driver.model';

@Component({
  selector: 'app-driver-selector',
  standalone: true,
  templateUrl: './driver-selector.component.html',
  styleUrl: './driver-selector.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DriverSelectorComponent {
  readonly controlId = input('driver');
  readonly drivers = input.required<readonly Driver[]>();
  readonly selectedDriverId = input<string | null>(null);
  readonly driverSelected = output<string>();

  onSelectionChange(event: Event): void {
    const select = event.currentTarget;
    if (select instanceof HTMLSelectElement && select.value !== '') {
      this.driverSelected.emit(select.value);
    }
  }
}
