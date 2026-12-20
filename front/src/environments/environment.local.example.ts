// Copia este archivo como environment.local.ts.
// Pega en devToken el JWT generado con dotnet user-jwts.
// Consulta la sección "Tokens de desarrollo" de README.md en la raíz.
// Inicia Angular con ng serve --configuration local.
import { environment as baseDevEnvironment } from './environment.development';
import type { Environment } from './environment.model';

export const environment: Environment = {
  ...baseDevEnvironment,
  devToken: 'pegar aquí',
};
