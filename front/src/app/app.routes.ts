import { Routes } from '@angular/router';
import { ACCESS_DENIED_ROUTE } from './core/auth/auth.constants';
import { AccessDeniedPage } from './core/auth/access-denied.page';
import { authGuard } from './core/auth/auth.guard';
import { ALLOWED_ROLES_DATA_KEY } from './core/auth/auth.constants';
import { roleGuard } from './core/auth/role.guard';

export const routes: Routes = [
  {
    path: 'orders',
    canActivate: [authGuard, roleGuard],
    data: { [ALLOWED_ROLES_DATA_KEY]: ['Operator'] },
    loadChildren: () =>
      import('./features/orders/orders.routes').then((module) => module.ordersRoutes),
  },
  { path: ACCESS_DENIED_ROUTE, component: AccessDeniedPage },
];
