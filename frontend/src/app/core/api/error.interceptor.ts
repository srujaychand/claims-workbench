import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthApi } from '../auth/auth-api';
import { AuthService } from '../auth/auth.service';
import { API_BASE_URL } from './api-config';
import { ApiError } from './api-error';

/**
 * Turns every API error into an {@link ApiError} (friendly message + trace ID), and on 401 for a signed-in
 * user ends the session and sends them to the login page (CLAUDE.md §9). A 401 from an /auth call is
 * "wrong credentials" or "not signed in" and is passed to the caller.
 */
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const baseUrl = inject(API_BASE_URL);
  const auth = inject(AuthService);
  const authApi = inject(AuthApi);
  const router = inject(Router);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || !request.url.startsWith(baseUrl)) return throwError(() => error);

      if (error.status === 401 && !authApi.isAuthUrl(request.url) && auth.isAuthenticated()) {
        auth.logout('expired', router.url);
      }
      return throwError(() => ApiError.from(error));
    }),
  );
};
