export type ApiValidationErrors = Readonly<Record<string, readonly string[]>>;

export interface ApiError {
  type: string | null;
  title: string | null;
  status: number;
  detail: string | null;
  instance: string | null;
  code: string | null;
  errors: ApiValidationErrors | null;
  message: string;
  body: unknown;
}
