import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { APP_ENVIRONMENT, AuthStore } from './auth.store';
import { environment as defaultEnvironment } from '../../../environments/environment';
import type { Environment } from '../../../environments/environment.model';

const NOW_SECONDS = 1_900_000_000;

describe('AuthStore', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date(NOW_SECONDS * 1000));
  });

  afterEach(() => {
    TestBed.resetTestingModule();
    vi.useRealTimers();
  });

  it('starts unauthenticated when devToken is empty', () => {
    const store = createStore({ production: false, devToken: '', apiBaseUrl: '' });

    expect(store.isAuthenticated()).toBe(false);
    expect(store.bearerToken()).toBeNull();
  });

  it('uses the imported environment as the default injection value', () => {
    TestBed.configureTestingModule({});
    const store = TestBed.inject(AuthStore);

    expect(TestBed.inject(APP_ENVIRONMENT)).toBe(defaultEnvironment);
    expect(store.isAuthenticated()).toBe(false);
    expect(store.bearerToken()).toBeNull();
  });

  it('reads the role from a valid Operator token', () => {
    const token = createToken({ role: 'Operator', exp: NOW_SECONDS + 60 });
    const store = createStore({ production: false, devToken: token, apiBaseUrl: '' });

    expect(store.isAuthenticated()).toBe(true);
    expect(store.role()).toBe('Operator');
    expect(store.bearerToken()).toBe(token);
  });

  it('reads the role and driverId from a valid Driver token', () => {
    const driverId = 'fa85f645-7174-4562-b3fc-2c963f66afa6';
    const store = createStore({
      production: false,
      devToken: createToken({ role: 'Driver', driverId, exp: NOW_SECONDS + 60 }),
      apiBaseUrl: '',
    });

    expect(store.isAuthenticated()).toBe(true);
    expect(store.role()).toBe('Driver');
    expect(store.driverId()).toBe(driverId);
  });

  it('rejects a malformed token', () => {
    const store = createStore({ production: false, devToken: 'not-a-jwt', apiBaseUrl: '' });

    expect(store.isAuthenticated()).toBe(false);
    expect(store.bearerToken()).toBeNull();
  });

  it('rejects a token with an invalid JSON payload', () => {
    const store = createStore({
      production: false,
      devToken: `${encodeBase64Url('{"alg":"none"}')}.${encodeBase64Url('{bad json}')}.${encodeBase64Url('fake-signature')}`,
      apiBaseUrl: '',
    });

    expect(store.isAuthenticated()).toBe(false);
  });

  it('rejects a token without a numeric expiration', () => {
    const store = createStore({
      production: false,
      devToken: createToken({ role: 'Operator', exp: '1900000060' }),
      apiBaseUrl: '',
    });

    expect(store.isAuthenticated()).toBe(false);
  });

  it('rejects an expired token', () => {
    const store = createStore({
      production: false,
      devToken: createToken({ role: 'Operator', exp: NOW_SECONDS - 1 }),
      apiBaseUrl: '',
    });

    expect(store.isAuthenticated()).toBe(false);
  });

  it('ignores devToken in production', () => {
    const token = createToken({ role: 'Operator', exp: NOW_SECONDS + 60 });
    const store = createStore({ production: true, devToken: token, apiBaseUrl: '' });

    expect(store.isAuthenticated()).toBe(false);
    expect(store.bearerToken()).toBeNull();
  });

  it('clears the in-memory session', () => {
    const token = createToken({ role: 'Operator', exp: NOW_SECONDS + 60 });
    const store = createStore({ production: false, devToken: token, apiBaseUrl: '' });

    store.clear();

    expect(store.isAuthenticated()).toBe(false);
    expect(store.role()).toBeNull();
    expect(store.driverId()).toBeNull();
    expect(store.bearerToken()).toBeNull();
  });
});

function createStore(environment: Environment): AuthStore {
  TestBed.configureTestingModule({
    providers: [{ provide: APP_ENVIRONMENT, useValue: environment }],
  });

  return TestBed.inject(AuthStore);
}

function createToken(payload: Record<string, unknown>): string {
  return [
    encodeBase64Url('{"alg":"none","typ":"JWT"}'),
    encodeBase64Url(JSON.stringify(payload)),
    encodeBase64Url('fake-signature'),
  ].join('.');
}

function encodeBase64Url(value: string): string {
  return btoa(value).replace(/=/g, '').replace(/\+/g, '-').replace(/\//g, '_');
}
