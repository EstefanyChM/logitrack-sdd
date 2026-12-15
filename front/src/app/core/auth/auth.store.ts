import { computed, inject, Injectable, InjectionToken, signal } from '@angular/core';
import { environment } from '../../../environments/environment';
import type { Environment } from '../../../environments/environment.model';

interface JwtClaims {
  role: string | null;
  driverId: string | null;
}

export const APP_ENVIRONMENT = new InjectionToken<Environment>('APP_ENVIRONMENT', {
  providedIn: 'root',
  factory: () => environment,
});

@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly appEnvironment = inject(APP_ENVIRONMENT);
  private readonly jwtToken = signal(this.getInitialToken());
  private readonly claims = computed(() => {
    const token = this.jwtToken();
    return token === null ? null : decodeJwtClaims(token);
  });

  readonly isAuthenticated = computed(() => this.claims() !== null);
  readonly role = computed(() => this.claims()?.role ?? null);
  readonly driverId = computed(() => this.claims()?.driverId ?? null);

  bearerToken(): string | null {
    return this.jwtToken();
  }

  clear(): void {
    this.jwtToken.set(null);
  }

  private getInitialToken(): string | null {
    const { production, devToken } = this.appEnvironment;
    return !production && devToken && decodeJwtClaims(devToken) !== null ? devToken : null;
  }
}

function decodeJwtClaims(token: string): JwtClaims | null {
  // Claims are for client-side state only; the backend remains responsible for signature validation.
  const segments = token.split('.');
  if (segments.length !== 3 || segments.some((segment) => segment.length === 0)) {
    return null;
  }

  const [encodedHeader, encodedPayload, encodedSignature] = segments;
  if (
    encodedHeader === undefined ||
    encodedPayload === undefined ||
    encodedSignature === undefined
  ) {
    return null;
  }

  const header = parseJsonObject(encodedHeader);
  const payload = parseJsonObject(encodedPayload);
  const signature = decodeBase64Url(encodedSignature);
  if (header === null || payload === null || signature === null || signature.length === 0) {
    return null;
  }

  const expiration = payload['exp'];
  if (
    typeof expiration !== 'number' ||
    !Number.isFinite(expiration) ||
    expiration <= Math.floor(Date.now() / 1000)
  ) {
    return null;
  }

  return {
    role: typeof payload['role'] === 'string' ? payload['role'] : null,
    driverId: typeof payload['driverId'] === 'string' ? payload['driverId'] : null,
  };
}

function parseJsonObject(encodedValue: string): Record<string, unknown> | null {
  const bytes = decodeBase64Url(encodedValue);
  if (bytes === null) {
    return null;
  }

  try {
    const parsed: unknown = JSON.parse(new TextDecoder('utf-8', { fatal: true }).decode(bytes));
    return typeof parsed === 'object' && parsed !== null && !Array.isArray(parsed)
      ? parsed as Record<string, unknown>
      : null;
  } catch {
    return null;
  }
}

function decodeBase64Url(value: string): Uint8Array | null {
  if (!/^[A-Za-z0-9_-]+$/.test(value) || value.length % 4 === 1) {
    return null;
  }

  try {
    const base64 = value.replace(/-/g, '+').replace(/_/g, '/');
    const padded = base64.padEnd(Math.ceil(base64.length / 4) * 4, '=');
    const binary = atob(padded);
    return Uint8Array.from(binary, (character) => character.charCodeAt(0));
  } catch {
    return null;
  }
}
