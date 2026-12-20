import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import type { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import type { ApiValidationErrors } from '../../../../core/http/api-error.model';
import type { CreateOrderRequest } from '../../models/create-order-request.model';

const MAX_TOTAL_AMOUNT = 9_999_999.99;
const MIN_TOTAL_AMOUNT = 0.01;

const requiredText: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  typeof control.value === 'string' && control.value.trim().length > 0
    ? null
    : { required: true };

const maxTwoDecimalPlaces: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const value: unknown = control.value;
  if (typeof value !== 'number' || !Number.isFinite(value)) {
    return null;
  }

  const decimalPlaces = value.toString().split('.')[1]?.length ?? 0;
  return decimalPlaces <= 2 ? null : { maxDecimalPlaces: true };
};

@Component({
  selector: 'app-create-order-form',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './create-order-form.component.html',
  styleUrl: './create-order-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CreateOrderFormComponent {
  readonly createOrder = output<CreateOrderRequest>();
  readonly serverErrors = input<ApiValidationErrors | null>(null);
  readonly serverErrorCleared = output<keyof CreateOrderRequest>();
  readonly minTotalAmount = MIN_TOTAL_AMOUNT;
  readonly maxTotalAmount = MAX_TOTAL_AMOUNT;
  readonly customerNameServerErrors = computed(
    () => this.serverErrors()?.['customerName'] ?? [],
  );
  readonly deliveryAddressServerErrors = computed(
    () => this.serverErrors()?.['deliveryAddress'] ?? [],
  );
  readonly totalAmountServerErrors = computed(
    () => this.serverErrors()?.['totalAmount'] ?? [],
  );

  readonly form = new FormGroup({
    customerName: new FormControl('', {
      nonNullable: true,
      validators: [requiredText, Validators.maxLength(120)],
    }),
    deliveryAddress: new FormControl('', {
      nonNullable: true,
      validators: [requiredText, Validators.maxLength(250)],
    }),
    totalAmount: new FormControl<number | null>(null, {
      validators: [
        Validators.required,
        Validators.min(MIN_TOTAL_AMOUNT),
        Validators.max(MAX_TOTAL_AMOUNT),
        maxTwoDecimalPlaces,
      ],
    }),
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { customerName, deliveryAddress, totalAmount } = this.form.getRawValue();
    if (totalAmount === null) {
      this.form.markAllAsTouched();
      return;
    }

    this.createOrder.emit({ customerName, deliveryAddress, totalAmount });
  }
}
