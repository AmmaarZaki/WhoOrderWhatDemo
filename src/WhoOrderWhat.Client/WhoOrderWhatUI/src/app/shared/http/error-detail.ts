import { HttpErrorResponse } from '@angular/common/http';

/** The server's explanation when it wrote one for the visitor, otherwise `fallback`. */
export function errorDetail(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse) || ![400, 409, 429, 503].includes(error.status)) {
    return fallback;
  }
  const detail: unknown = error.error?.detail;
  return typeof detail === 'string' ? detail : fallback;
}
