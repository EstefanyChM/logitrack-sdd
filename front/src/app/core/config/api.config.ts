import { InjectionToken } from '@angular/core';
import { environment } from '../../../environments/environment';

export const API_ROOT = '/api/v1';

export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => buildApiBaseUrl(environment.apiBaseUrl),
});

export function buildApiBaseUrl(environmentBaseUrl: string): string {
  return `${environmentBaseUrl.replace(/\/+$/, '')}${API_ROOT}`;
}

export function isLogiTrackApiRequest(requestUrl: string, apiBaseUrl: string): boolean {
  const documentBaseUrl = typeof document === 'undefined' ? undefined : document.baseURI;
  const apiUrl = parseUrl(apiBaseUrl, documentBaseUrl);
  if (apiUrl === null) {
    return false;
  }

  const request = parseUrl(requestUrl, documentBaseUrl ?? apiUrl.href);
  if (request === null || request.origin !== apiUrl.origin) {
    return false;
  }

  const apiPath = apiUrl.pathname.replace(/\/+$/, '') || '/';
  return request.pathname === apiPath || request.pathname.startsWith(`${apiPath}/`);
}

function parseUrl(value: string, baseUrl?: string): URL | null {
  try {
    return baseUrl === undefined ? new URL(value) : new URL(value, baseUrl);
  } catch {
    return null;
  }
}
