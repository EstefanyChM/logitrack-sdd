import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { ACCESS_DENIED_PATH, ALLOWED_ROLES_DATA_KEY } from './auth.constants';
import { AuthStore } from './auth.store';

export const roleGuard: CanActivateFn = (route) => {
  const authStore = inject(AuthStore);
  const router = inject(Router);
  const configuredRoles: unknown = route.data[ALLOWED_ROLES_DATA_KEY];
  const allowedRoles = Array.isArray(configuredRoles)
    ? configuredRoles.filter((role: unknown): role is string => typeof role === 'string')
    : [];
  const role = authStore.role();

  return authStore.isAuthenticated() && role !== null && allowedRoles.includes(role)
    ? true
    : router.createUrlTree([ACCESS_DENIED_PATH]);
};
