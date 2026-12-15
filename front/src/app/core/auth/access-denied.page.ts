import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
  template: `
    <main>
      <h1>{{ heading }}</h1>
      <p>{{ message }}</p>
    </main>
  `,
})
export class AccessDeniedPage {
  protected readonly heading = 'Acceso denegado';
  protected readonly message = 'No se puede acceder a este recurso.';
}
