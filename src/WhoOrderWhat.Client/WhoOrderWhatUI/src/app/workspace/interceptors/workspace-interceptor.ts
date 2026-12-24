import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { DOCUMENT, inject } from '@angular/core';
import { tap } from 'rxjs';

/**
 * Tells the server the visitor's time zone, so "tomorrow" means their tomorrow. Also reloads the
 * app when the workspace has expired: starting up again is what creates a fresh one.
 */
export const workspaceInterceptor: HttpInterceptorFn = (request, next) => {
  const document = inject(DOCUMENT);
  const timeZone = Intl.DateTimeFormat().resolvedOptions().timeZone;

  return next(request.clone({ setHeaders: timeZone ? { 'X-Time-Zone': timeZone } : {} })).pipe(
    tap({
      error: (error: unknown) => {
        // Opening a workspace never answers 401, so this cannot loop.
        if (error instanceof HttpErrorResponse && error.status === 401) {
          document.location.reload();
        }
      },
    }),
  );
};
