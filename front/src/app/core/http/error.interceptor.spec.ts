import {
  HttpClient,
  HttpRequest,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { throwError } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthStore } from '../auth/auth.store';
import { API_BASE_URL } from '../config/api.config';
import { NotificationService } from '../notifications/notification.service';
import { errorInterceptor } from './error.interceptor';

const API_URL = 'http://localhost:5239/api/v1';

describe('errorInterceptor', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    TestBed.resetTestingModule();
  });

  it('normalizes RFC 9457 fields and uses the HTTP status as authoritative', () => {
    configureErrorClient();
    const result = executeRequest(`${API_URL}/orders`, {
      type: 'https://example.test/problem',
      title: 'Bad Request',
      status: 422,
      detail: 'The request is invalid.',
      instance: '/api/v1/orders',
      code: 'validation.failed',
    }, 400, 'Bad Request');

    expect(result).toMatchObject({
      type: 'https://example.test/problem',
      title: 'Bad Request',
      status: 400,
      detail: 'The request is invalid.',
      instance: '/api/v1/orders',
      code: 'validation.failed',
    });
  });

  it('normalizes validation errors by field', () => {
    configureErrorClient();
    const result = executeRequest(`${API_URL}/orders`, {
      title: 'Bad Request',
      status: 400,
      code: 'validation.failed',
      errors: { customerName: ['Es obligatorio.'], totalAmount: ['Debe ser mayor que cero.'] },
    }, 400, 'Bad Request');

    expect(result).toMatchObject({
      status: 400,
      errors: {
        customerName: ['Es obligatorio.'],
        totalAmount: ['Debe ser mayor que cero.'],
      },
    });
  });

  it('preserves unexpected response bodies and HTTP error information', () => {
    configureErrorClient();
    const unexpectedBody = ['unexpected', { message: 'gateway response' }];
    const result = executeRequest(`${API_URL}/orders`, unexpectedBody, 502, 'Bad Gateway');

    expect(result).toMatchObject({
      status: 502,
      title: 'Bad Gateway',
      body: unexpectedBody,
    });
    expect(result).toHaveProperty('message', expect.stringContaining('502'));
  });

  it('clears the session and redirects for a LogiTrack 401', () => {
    const setup = configureErrorClient();
    const result = executeRequest(`${API_URL}/orders`, { code: 'auth.unauthorized' }, 401, 'Unauthorized');

    expect(result).toMatchObject({ status: 401 });
    expect(setup.clear).toHaveBeenCalledOnce();
    expect(setup.navigateByUrl).toHaveBeenCalledWith('/acceso-denegado');
  });

  it('keeps the session for a LogiTrack 403', () => {
    const setup = configureErrorClient();
    executeRequest(`${API_URL}/orders`, { code: 'auth.forbidden' }, 403, 'Forbidden');

    expect(setup.clear).not.toHaveBeenCalled();
    expect(setup.navigateByUrl).not.toHaveBeenCalled();
  });

  it('does not clear the session or redirect for an external 401', () => {
    const setup = configureErrorClient();
    executeRequest('https://outside.example/api/v1/orders', {}, 401, 'Unauthorized');

    expect(setup.clear).not.toHaveBeenCalled();
    expect(setup.navigateByUrl).not.toHaveBeenCalled();
  });

  it('does not close the session for errors other than 401', () => {
    const setup = configureErrorClient();
    executeRequest(`${API_URL}/orders`, {}, 500, 'Internal Server Error');

    expect(setup.clear).not.toHaveBeenCalled();
  });

  it('does not redirect again when already on the access-denied route', () => {
    const setup = configureErrorClient('/acceso-denegado?from=api');
    executeRequest(`${API_URL}/orders`, {}, 401, 'Unauthorized');

    expect(setup.clear).toHaveBeenCalledOnce();
    expect(setup.navigateByUrl).not.toHaveBeenCalled();
  });

  it('does not invoke NotificationService', () => {
    const setup = configureErrorClient();
    executeRequest(`${API_URL}/orders`, {}, 500, 'Internal Server Error');

    expect(setup.notifications.add).not.toHaveBeenCalled();
  });

  it('preserves non-HTTP errors without normalizing them', () => {
    configureErrorClient();
    const unexpectedError = new Error('unexpected interceptor failure');
    let receivedError: unknown;
    const request = new HttpRequest('GET', `${API_URL}/orders`);
    const response = TestBed.runInInjectionContext(() =>
      errorInterceptor(request, () => throwError(() => unexpectedError)),
    );

    response.subscribe({
      error: (error: unknown) => {
        receivedError = error;
      },
    });

    expect(receivedError).toBe(unexpectedError);
  });
});

function configureErrorClient(routerUrl = '/orders'): {
  clear: ReturnType<typeof vi.fn>;
  navigateByUrl: ReturnType<typeof vi.fn>;
  notifications: {
    add: ReturnType<typeof vi.fn>;
    dismiss: ReturnType<typeof vi.fn>;
    clear: ReturnType<typeof vi.fn>;
  };
} {
  const clear = vi.fn();
  const navigateByUrl = vi.fn().mockResolvedValue(true);
  const notifications = {
    add: vi.fn(),
    dismiss: vi.fn(),
    clear: vi.fn(),
  };

  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([errorInterceptor])),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: API_URL },
      { provide: AuthStore, useValue: { clear } },
      { provide: Router, useValue: { url: routerUrl, navigateByUrl } },
      { provide: NotificationService, useValue: notifications },
    ],
  });

  return { clear, navigateByUrl, notifications };
}

function executeRequest(url: string, body: object, status: number, statusText: string): unknown {
  let result: unknown;
  TestBed.inject(HttpClient).get(url).subscribe({
    error: (error: unknown) => {
      result = error;
    },
  });
  TestBed.inject(HttpTestingController)
    .expectOne(url)
    .flush(body, { status, statusText });

  return result;
}

