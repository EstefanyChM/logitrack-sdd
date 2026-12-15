import { HttpErrorResponse } from '@angular/common/http';
import { ApiError, ApiValidationErrors } from './api-error.model';

export function normalizeApiError(error: HttpErrorResponse): ApiError {
  const body: unknown = error.error;
  const problem = isRecord(body) ? body : null;

  return {
    type: readString(problem?.['type']),
    title: readString(problem?.['title']) ?? (error.statusText || null),
    status: error.status,
    detail:
      readString(problem?.['detail']) ??
      (typeof body === 'string' ? body : error.message || null),
    instance: readString(problem?.['instance']),
    code: readString(problem?.['code']),
    errors: readValidationErrors(problem?.['errors']),
    message: error.message,
    body,
  };
}

function isRecord(value: unknown): value is Record<string, unknown> {
  if (typeof value !== 'object' || value === null || Array.isArray(value)) {
    return false;
  }

  const prototype = Object.getPrototypeOf(value);
  return prototype === Object.prototype || prototype === null;
}

function readString(value: unknown): string | null {
  return typeof value === 'string' ? value : null;
}

function readValidationErrors(value: unknown): ApiValidationErrors | null {
  if (!isRecord(value)) {
    return null;
  }

  const errors: Record<string, readonly string[]> = {};
  for (const [field, messages] of Object.entries(value)) {
    if (!Array.isArray(messages) || !messages.every((message: unknown) => typeof message === 'string')) {
      return null;
    }

    errors[field] = messages;
  }

  return errors;
}
