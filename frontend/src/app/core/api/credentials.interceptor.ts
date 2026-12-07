import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { API_BASE_URL } from './api-config';

/**
 * Sends our API requests with credentials, so the browser attaches the HttpOnly session cookie.
 * No token is ever handled in script (CLAUDE.md §8). Other hosts never get credentials.
 */
export const credentialsInterceptor: HttpInterceptorFn = (request, next) =>
  request.url.startsWith(inject(API_BASE_URL)) ? next(request.clone({ withCredentials: true })) : next(request);
