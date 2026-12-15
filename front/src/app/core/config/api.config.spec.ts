import { describe, expect, it } from 'vitest';
import { buildApiBaseUrl, isLogiTrackApiRequest } from './api.config';

describe('API configuration', () => {
  it('joins the configured origin and API root without duplicate slashes', () => {
    expect(buildApiBaseUrl('http://localhost:5239///')).toBe('http://localhost:5239/api/v1');
    expect(buildApiBaseUrl('')).toBe('/api/v1');
  });

  it('matches only the configured origin and API path segment', () => {
    const apiBaseUrl = 'http://localhost:5239/api/v1';

    expect(isLogiTrackApiRequest('http://localhost:5239/api/v1/orders', apiBaseUrl)).toBe(true);
    expect(isLogiTrackApiRequest('http://localhost:5239/api/v1', apiBaseUrl)).toBe(true);
    expect(isLogiTrackApiRequest('http://localhost:5239/api/v10/orders', apiBaseUrl)).toBe(false);
    expect(isLogiTrackApiRequest('http://localhost:5239/api/v1-extra/orders', apiBaseUrl)).toBe(false);
    expect(isLogiTrackApiRequest('https://outside.example/api/v1/orders', apiBaseUrl)).toBe(false);
  });
});
