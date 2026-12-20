import type { Environment } from '../../../environments/environment.model';

export function getInitialDevToken<T>(
  environment: Environment,
  decodeToken: (token: string) => T | null,
): string | null {
  void environment;
  void decodeToken;
  return null;
}
