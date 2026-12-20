import type { Environment } from '../../../environments/environment.model';

export function getInitialDevToken<T>(
  environment: Environment,
  decodeToken: (token: string) => T | null,
): string | null {
  const { production, devToken } = environment;
  return !production && devToken && decodeToken(devToken) !== null ? devToken : null;
}
