import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { API_BASE_URL, isLogiTrackApiRequest } from '../config/api.config';
import { AuthStore } from '../auth/auth.store';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(AuthStore).bearerToken();
  const apiBaseUrl = inject(API_BASE_URL);

  if (
    token === null ||
    request.headers.has('Authorization') ||
    !isLogiTrackApiRequest(request.url, apiBaseUrl)
  ) {
    return next(request);
  }

  return next(
    request.clone({
      setHeaders: { Authorization: `Bearer ${token}` },
    }),
  );
};
