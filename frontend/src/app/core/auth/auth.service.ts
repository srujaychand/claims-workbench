import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, firstValueFrom, map, of, tap } from 'rxjs';
import { LoginRequest, User } from '../../models/auth.models';
import { AuthApi } from './auth-api';

/** Why the user landed on the login page; the page shows a matching message. */
export type SignOutReason = 'signed-out' | 'expired';

/**
 * Who is signed in. The session token lives only in an HttpOnly cookie (CLAUDE.md §8), so this service
 * never sees it: it keeps the user in memory and asks the API (GET /auth/me) on start-up whether a
 * session exists. Hiding UI by role is cosmetic; the backend enforces every rule.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(AuthApi);
  private readonly router = inject(Router);

  private readonly currentUser = signal<User | null>(null);
  private expiryTimer: ReturnType<typeof setTimeout> | undefined;

  readonly user = this.currentUser.asReadonly();
  readonly isAuthenticated = computed(() => this.currentUser() !== null);
  readonly isSupervisor = computed(() => this.currentUser()?.role === 'Supervisor');

  /** App start-up: restore the session from the cookie, if there is one. Never fails. */
  restore(): Promise<void> {
    return firstValueFrom(
      this.api.me().pipe(
        tap((user) => this.currentUser.set(user)),
        map(() => undefined),
        catchError(() => of(undefined)), // 401 (or API down): start signed out
      ),
    );
  }

  login(request: LoginRequest): Observable<User> {
    return this.api.login(request).pipe(
      tap((response) => {
        this.currentUser.set(response.user);
        this.scheduleExpiry(response.expiresAt);
      }),
      map((response) => response.user),
    );
  }

  /** Ends the session and goes to the login page, coming back to returnUrl after signing in again. */
  logout(reason: SignOutReason = 'signed-out', returnUrl?: string): void {
    this.clear();
    // Best effort: if the call fails the cookie still expires with the token.
    this.api.logout().pipe(catchError(() => of(undefined))).subscribe();
    const queryParams = { reason, ...(returnUrl && returnUrl !== '/' ? { returnUrl } : {}) };
    void this.router.navigate(['/login'], { queryParams });
  }

  private clear(): void {
    clearTimeout(this.expiryTimer);
    this.currentUser.set(null);
  }

  /** Signs out when the token expires, instead of waiting for the next call to fail with 401. */
  private scheduleExpiry(expiresAt: string): void {
    clearTimeout(this.expiryTimer);
    const ms = Date.parse(expiresAt) - Date.now();
    if (Number.isFinite(ms) && ms > 0) {
      this.expiryTimer = setTimeout(() => this.logout('expired', this.router.url), ms);
    }
  }
}
