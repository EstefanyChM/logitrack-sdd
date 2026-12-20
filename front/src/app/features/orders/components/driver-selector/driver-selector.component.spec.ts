import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { DriverSelectorComponent } from './driver-selector.component';
import type { Driver } from '../../models/driver.model';

describe('DriverSelectorComponent', () => {
  const drivers: Driver[] = [
    { id: 'driver-1', fullName: 'Ana Ruiz', isActive: true },
    { id: 'driver-2', fullName: 'Luis Soto', isActive: false },
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DriverSelectorComponent],
    }).compileComponents();
  });

  it('creates the component and displays all received drivers', () => {
    const fixture = TestBed.createComponent(DriverSelectorComponent);
    fixture.componentRef.setInput('drivers', drivers);
    fixture.detectChanges();

    const options = Array.from(
      fixture.nativeElement.querySelectorAll('option'),
      (option: HTMLOptionElement) => option.textContent?.trim(),
    );

    expect(fixture.componentInstance).toBeTruthy();
    expect(options).toEqual(['Selecciona un conductor', 'Ana Ruiz', 'Luis Soto']);
  });

  it('reflects the selected driver input', () => {
    const fixture = TestBed.createComponent(DriverSelectorComponent);
    fixture.componentRef.setInput('drivers', drivers);
    fixture.componentRef.setInput('selectedDriverId', 'driver-2');
    fixture.detectChanges();

    const select = fixture.nativeElement.querySelector('select') as HTMLSelectElement;
    expect(select.value).toBe('driver-2');
  });

  it('emits the identifier selected by the user', () => {
    const fixture = TestBed.createComponent(DriverSelectorComponent);
    fixture.componentRef.setInput('drivers', drivers);
    fixture.detectChanges();
    const emitted: string[] = [];
    fixture.componentInstance.driverSelected.subscribe((driverId) => emitted.push(driverId));
    const select = fixture.nativeElement.querySelector('select') as HTMLSelectElement;

    select.value = 'driver-1';
    select.dispatchEvent(new Event('change'));

    expect(emitted).toEqual(['driver-1']);
  });
});
