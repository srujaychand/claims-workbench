import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { LoginRequest, LoginResponse, User } from '../../models/auth.models';
import { API_BASE_URL } from '../api/api-config';

/** HTTP calls for /auth (contract §5.1). No state: see AuthService. */
@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** Sets the HttpOnly session cookie; the body carries only the user and expiry. */
  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.baseUrl}/auth/login`, request);
  }

  /** Clears the session cookie (the browser can't, because scripts can't touch it). */
  logout(): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/auth/logout`, null);
  }

  me(): Observable<User> {
    return this.http.get<User>(`${this.baseUrl}/auth/me`);
  }

  /** Auth calls whose 401 means "not signed in" rather than "your session just ended". */
  isAuthUrl(url: string): boolean {
    return url.startsWith(`${this.baseUrl}/auth/`);
  }
}
