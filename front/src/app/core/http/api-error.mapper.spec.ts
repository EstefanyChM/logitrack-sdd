import { HttpErrorResponse } from '@angular/common/http';
import { describe, expect, it } from 'vitest';
import { normalizeApiError } from './api-error.mapper';

describe('normalizeApiError', () => {
  it('preserves ProblemDetails fields and uses the HTTP status as authoritative', () => {
    const body = {
      type: 'https://example.test/validation',
      title: 'Validation failed',
      status: 422,
      detail: 'One or more fields are invalid.',
      instance: '/api/v1/orders',
      code: 'validation.failed',
      errors: {
        customerName: ['Nombre obligatorio.', 'El nombre es demasiado largo.'],
        totalAmount: ['El monto debe ser mayor que cero.'],
      },
    };
    const response = httpError(body, 400, 'Bad Request');

    expect(normalizeApiError(response)).toEqual({
      type: body.type,
      title: body.title,
      status: 400,
      detail: body.detail,
      instance: body.instance,
      code: body.code,
      errors: body.errors,
      message: response.message,
      body,
    });
  });

  it('uses null when a valid ProblemDetails response has no errors extension', () => {
    const body = {
      type: 'https://example.test/not-found',
      title: 'Not Found',
      status: 404,
      detail: 'The order was not found.',
      instance: '/api/v1/orders/123',
      code: 'order.not_found',
    };

    expect(normalizeApiError(httpError(body, 404, 'Not Found')).errors).toBeNull();
  });

  it.each([
    ['an array body', ['unexpected', { message: 'gateway response' }]],
    ['a string body', 'Bad gateway response'],
  ])('does not interpret %s as ProblemDetails', (_description, body) => {
    const result = normalizeApiError(httpError(body, 502, 'Bad Gateway'));

    expect(result).toMatchObject({
      status: 502,
      title: 'Bad Gateway',
      code: null,
      errors: null,
      body,
    });
  });

  it('handles an HTTP error with no response body without inventing validation errors', () => {
    const response = httpError(null, 500, 'Internal Server Error');
    const result = normalizeApiError(response);

    expect(result).toMatchObject({
      type: null,
      title: 'Internal Server Error',
      status: 500,
      detail: response.message,
      instance: null,
      code: null,
      errors: null,
      body: null,
    });
  });

  it.each([
    ['a string', 'not-a-dictionary'],
    ['an array', ['not', 'a', 'dictionary']],
    ['a Map', new Map([['customerName', ['message']]])],
    ['a non-array field value', { customerName: 'not-an-array' }],
    ['a field array containing a non-string', { customerName: ['valid', 42] }],
  ])('rejects %s validation errors as a field-error dictionary', (_description, errors) => {
    const result = normalizeApiError(
      httpError({ code: 'validation.failed', errors }, 400, 'Bad Request'),
    );

    expect(result.code).toBe('validation.failed');
    expect(result.errors).toBeNull();
  });

  it('ignores ProblemDetails properties with invalid types', () => {
    const response = httpError(
      {
        type: 42,
        title: ['invalid'],
        status: '400',
        detail: false,
        instance: {},
        code: 400,
        errors: { customerName: ['valid'] },
      },
      400,
      'Bad Request',
    );
    const result = normalizeApiError(response);

    expect(result).toMatchObject({
      type: null,
      title: 'Bad Request',
      status: 400,
      detail: response.message,
      instance: null,
      code: null,
      errors: { customerName: ['valid'] },
    });
  });
});

function httpError(body: unknown, status: number, statusText: string): HttpErrorResponse {
  return new HttpErrorResponse({
    error: body,
    status,
    statusText,
    url: '/api/v1/orders',
  });
}
