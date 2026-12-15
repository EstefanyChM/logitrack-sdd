import { Routes } from '@angular/router';
import { ACCESS_DENIED_ROUTE } from './core/auth/auth.constants';
import { AccessDeniedPage } from './core/auth/access-denied.page';

export const routes: Routes = [
  { path: ACCESS_DENIED_ROUTE, component: AccessDeniedPage },
];
