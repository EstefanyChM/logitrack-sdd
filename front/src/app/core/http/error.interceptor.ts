import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { API_BASE_URL, isLogiTrackApiRequest } from '../config/api.config';
import { ACCESS_DENIED_PATH } from '../auth/auth.constants';
import { AuthStore } from '../auth/auth.store';
import { normalizeApiError } from './api-error.mapper';

export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const authStore = inject(AuthStore);
  const apiBaseUrl = inject(API_BASE_URL);
  const router = inject(Router);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) {
        return throwError(() => error);
      }

      const apiError = normalizeApiError(error);
      if (apiError.status === 401 && isLogiTrackApiRequest(request.url, apiBaseUrl)) {
        authStore.clear();

        if (!isAccessDeniedUrl(router.url)) {
          void router.navigateByUrl(ACCESS_DENIED_PATH);
        }
      }

      return throwError(() => apiError);
    }),
  );
};

function isAccessDeniedUrl(url: string): boolean {
  const pathname = url.split(/[?#]/, 1)[0]?.replace(/\/+$/, '');
  return pathname === ACCESS_DENIED_PATH;
}
