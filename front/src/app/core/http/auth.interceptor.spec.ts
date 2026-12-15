import {
  HttpClient,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthStore } from '../auth/auth.store';
import { API_BASE_URL } from '../config/api.config';
import { authInterceptor } from './auth.interceptor';

const API_URL = 'http://localhost:5239/api/v1';

describe('authInterceptor', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    TestBed.resetTestingModule();
  });

  it('adds a bearer token to a LogiTrack API request', () => {
    configureHttpClient('jwt-token');
    TestBed.inject(HttpClient).get(`${API_URL}/orders`).subscribe();

    const request = TestBed.inject(HttpTestingController).expectOne(`${API_URL}/orders`);
    expect(request.request.headers.get('Authorization')).toBe('Bearer jwt-token');
    request.flush([]);
  });

  it('does not add Authorization when the store has no token', () => {
    configureHttpClient(null);
    TestBed.inject(HttpClient).get(`${API_URL}/orders`).subscribe();

    const request = TestBed.inject(HttpTestingController).expectOne(`${API_URL}/orders`);
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush([]);
  });

  it('does not add a token to an external request', () => {
    configureHttpClient('jwt-token');
    const externalUrl = 'https://outside.example/api/v1/orders';
    TestBed.inject(HttpClient).get(externalUrl).subscribe();

    const request = TestBed.inject(HttpTestingController).expectOne(externalUrl);
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush([]);
  });

  it('preserves a preexisting Authorization header and all other request data', () => {
    configureHttpClient('jwt-token');
    const body = { note: 'keep request unchanged' };
    TestBed.inject(HttpClient)
      .post(`${API_URL}/orders`, body, {
        headers: { Authorization: 'Basic existing', 'X-Trace-Id': 'trace-1' },
      })
      .subscribe();

    const request = TestBed.inject(HttpTestingController).expectOne(`${API_URL}/orders`);
    expect(request.request.headers.get('Authorization')).toBe('Basic existing');
    expect(request.request.headers.get('X-Trace-Id')).toBe('trace-1');
    expect(request.request.body).toEqual(body);
    request.flush({});
  });

  it.each([
    `${API_URL}0/orders`,
    `${API_URL}-extra/orders`,
  ])('does not treat a similar path as the LogiTrack API: %s', (url) => {
    configureHttpClient('jwt-token');
    TestBed.inject(HttpClient).get(url).subscribe();

    const request = TestBed.inject(HttpTestingController).expectOne(url);
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush([]);
  });
});

function configureHttpClient(token: string | null): void {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([authInterceptor])),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: API_URL },
      {
        provide: AuthStore,
        useValue: { bearerToken: vi.fn(() => token) },
      },
    ],
  });
}
