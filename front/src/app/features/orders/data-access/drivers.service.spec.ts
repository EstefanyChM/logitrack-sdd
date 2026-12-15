import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { API_BASE_URL } from '../../../core/config/api.config';
import type { Driver } from '../models/driver.model';
import { DriversService } from './drivers.service';

const drivers: Driver[] = [
  { id: 'driver-1', fullName: 'Carlos Quispe', isActive: true },
];

describe('DriversService', () => {
  let service: DriversService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: '/api/v1' },
        DriversService,
      ],
    });

    service = TestBed.inject(DriversService);
  });

  afterEach(() => {
    try {
      TestBed.inject(HttpTestingController).verify();
    } finally {
      TestBed.resetTestingModule();
    }
  });

  it('gets drivers without an active parameter when no filter is supplied', () => {
    let response: Driver[] | undefined;

    service.getAll().subscribe((result) => {
      response = result;
    });

    const request = TestBed.inject(HttpTestingController).expectOne('/api/v1/drivers');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.has('active')).toBe(false);
    request.flush(drivers);

    expect(response).toEqual(drivers);
  });

  it('sends active=true when filtering active drivers', () => {
    service.getAll(true).subscribe();

    const request = TestBed.inject(HttpTestingController).expectOne(
      '/api/v1/drivers?active=true',
    );
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('active')).toBe('true');
    request.flush(drivers);
  });

  it('sends active=false when filtering inactive drivers', () => {
    service.getAll(false).subscribe();

    const request = TestBed.inject(HttpTestingController).expectOne(
      '/api/v1/drivers?active=false',
    );
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('active')).toBe('false');
    request.flush([]);
  });
});
