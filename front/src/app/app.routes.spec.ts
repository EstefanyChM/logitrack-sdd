import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  provideRouter,
  Router,
  Routes,
  RouterStateSnapshot,
  UrlTree,
} from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { ACCESS_DENIED_ROUTE, ALLOWED_ROLES_DATA_KEY } from './core/auth/auth.constants';
import { AccessDeniedPage } from './core/auth/access-denied.page';
import { AuthStore } from './core/auth/auth.store';
import { authGuard } from './core/auth/auth.guard';
import { roleGuard } from './core/auth/role.guard';
import { routes } from './app.routes';

describe('application routes', () => {
  afterEach(() => TestBed.resetTestingModule());

  it('lazy-loads the Orders route configuration and its default page', async () => {
    const ordersRoute = getOrdersRoute();
    const loadChildren = ordersRoute.loadChildren;

    expect(loadChildren).toBeTypeOf('function');
    if (loadChildren === undefined) {
      throw new Error('Orders route does not define lazy-loaded routes.');
    }

    const loadedRoutes = await loadChildren();
    if (!Array.isArray(loadedRoutes)) {
      throw new Error('Orders route did not return child routes.');
    }

    const childRoutes = loadedRoutes as Routes;
    expect(childRoutes).toHaveLength(1);
    expect(childRoutes[0]?.path).toBe('');
    expect(childRoutes[0]?.loadComponent).toBeTypeOf('function');
  });

  it('associates authentication and Operator-role guards with the real Orders route', () => {
    const ordersRoute = getOrdersRoute();

    expect(ordersRoute.canActivate).toEqual([authGuard, roleGuard]);
    expect(ordersRoute.data?.[ALLOWED_ROLES_DATA_KEY]).toEqual(['Operator']);
  });

  it('redirects an unauthenticated user using the Orders route guard', () => {
    configureGuardTest({ isAuthenticated: () => false, role: () => null });
    const result = runOrdersGuard(0);

    expect(result).toBeInstanceOf(UrlTree);
    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/acceso-denegado');
  });

  it('rejects a Driver and allows an Operator through the real Orders route guards', () => {
    configureGuardTest({ isAuthenticated: () => true, role: () => 'Driver' });
    expect(runOrdersGuard(0)).toBe(true);
    const driverResult = runOrdersGuard(1);
    expect(driverResult).toBeInstanceOf(UrlTree);
    expect(TestBed.inject(Router).serializeUrl(driverResult as UrlTree)).toBe('/acceso-denegado');

    TestBed.resetTestingModule();
    configureGuardTest({ isAuthenticated: () => true, role: () => 'Operator' });
    expect(runOrdersGuard(0)).toBe(true);
    expect(runOrdersGuard(1)).toBe(true);
  });

  it('keeps the access-denied route public and reachable', async () => {
    const accessDeniedRoute = routes.find((route) => route.path === ACCESS_DENIED_ROUTE);
    expect(accessDeniedRoute).toBeDefined();
    expect(accessDeniedRoute?.canActivate).toBeUndefined();

    TestBed.configureTestingModule({
      imports: [AccessDeniedPage],
      providers: [provideRouter(routes)],
    });
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/acceso-denegado');

    expect(TestBed.inject(Router).url).toBe('/acceso-denegado');
    expect(harness.routeNativeElement?.textContent).toContain('Acceso denegado');
  });
});

function getOrdersRoute() {
  const route = routes.find((candidate) => candidate.path === 'orders');
  if (route === undefined) {
    throw new Error('Orders route is not configured.');
  }

  return route;
}

function configureGuardTest(authState: {
  isAuthenticated: () => boolean;
  role: () => string | null;
}): void {
  TestBed.configureTestingModule({
    providers: [
      provideRouter(routes),
      { provide: AuthStore, useValue: authState },
    ],
  });
}

function runOrdersGuard(index: number): boolean | UrlTree {
  const ordersRoute = getOrdersRoute();
  const guard = ordersRoute.canActivate?.[index];
  const canActivate =
    guard === authGuard ? authGuard : guard === roleGuard ? roleGuard : null;
  if (canActivate === null) {
    throw new Error(`Orders route guard at index ${index} is not a function.`);
  }

  const routeSnapshot = {
    data: ordersRoute.data ?? {},
  } as ActivatedRouteSnapshot;
  const stateSnapshot = { url: '/orders' } as RouterStateSnapshot;
  const result = TestBed.runInInjectionContext(() =>
    canActivate(routeSnapshot, stateSnapshot),
  );
  if (typeof result === 'boolean' || result instanceof UrlTree) {
    return result;
  }

  throw new Error('Orders guards must return a synchronous boolean or UrlTree.');
}
