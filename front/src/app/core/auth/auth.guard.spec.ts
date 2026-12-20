import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ACCESS_DENIED_ROUTE } from './auth.constants';
import { AccessDeniedPage } from './access-denied.page';
import { authGuard } from './auth.guard';
import { AuthStore } from './auth.store';
import { roleGuard } from './role.guard';

@Component({
  standalone: true,
  template: '<p>{{ content }}</p>',
})
class ProtectedPage {
  protected readonly content = 'Protected content';
}

describe('authentication guards', () => {
  afterEach(() => {
    TestBed.resetTestingModule();
    vi.restoreAllMocks();
  });

  it('redirects an unauthenticated user to the public access-denied route', async () => {
    configureTestRouter({ isAuthenticated: () => false, role: () => null });
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/protected');

    expect(TestBed.inject(Router).url).toBe('/acceso-denegado');
    expect(harness.routeNativeElement?.textContent).toContain('Acceso denegado');
  });

  it('allows an authenticated user through the authentication guard', async () => {
    configureTestRouter({ isAuthenticated: () => true, role: () => 'Operator' });
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/protected');

    expect(TestBed.inject(Router).url).toBe('/protected');
    expect(harness.routeNativeElement?.textContent).toContain('Protected content');
  });

  it('allows a user whose role is listed in route data', async () => {
    configureTestRouter({ isAuthenticated: () => true, role: () => 'Operator' });
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/operators');

    expect(TestBed.inject(Router).url).toBe('/operators');
  });

  it('redirects an authenticated user whose role is not allowed', async () => {
    configureTestRouter({ isAuthenticated: () => true, role: () => 'Driver' });
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/operators');

    expect(TestBed.inject(Router).url).toBe('/acceso-denegado');
  });

  it('does not access browser storage while evaluating guards', async () => {
    const getItem = vi.spyOn(Storage.prototype, 'getItem');
    const setItem = vi.spyOn(Storage.prototype, 'setItem');
    const removeItem = vi.spyOn(Storage.prototype, 'removeItem');
    configureTestRouter({ isAuthenticated: () => false, role: () => null });
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/protected');

    expect(getItem).not.toHaveBeenCalled();
    expect(setItem).not.toHaveBeenCalled();
    expect(removeItem).not.toHaveBeenCalled();
  });
});

function configureTestRouter(authState: {
  isAuthenticated: () => boolean;
  role: () => string | null;
}): void {
  TestBed.configureTestingModule({
    imports: [AccessDeniedPage, ProtectedPage],
    providers: [
      provideRouter([
        { path: 'protected', component: ProtectedPage, canActivate: [authGuard] },
        {
          path: 'operators',
          component: ProtectedPage,
          canActivate: [roleGuard],
          data: { roles: ['Operator'] },
        },
        { path: ACCESS_DENIED_ROUTE, component: AccessDeniedPage },
      ]),
      { provide: AuthStore, useValue: authState },
    ],
  });
}
