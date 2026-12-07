import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subject, catchError, of, switchMap, tap, throwError } from 'rxjs';
import { ApiError } from '../../core/api/api-error';
import { ClaimsApi } from '../../core/api/claims-api';
import { ClaimDetail, TransitionRequest, UpdateClaimRequest } from '../../models/claim.models';

/**
 * State of the claim being viewed, shared by the header, form, dialogs and tabs. Provided by the
 * detail page, so it lives exactly as long as the page.
 *
 * Writes to the claim row send the version the user was looking at (If-Match). On 409 the latest claim
 * is loaded and the error is passed on, so the caller can tell the user and keep their input (§9).
 */
@Injectable()
export class ClaimDetailStore {
  private readonly api = inject(ClaimsApi);

  private readonly claimState = signal<ClaimDetail | null>(null);
  readonly claim = this.claimState.asReadonly();
  readonly loading = signal(false);
  readonly loadError = signal<ApiError | null>(null);

  /** Increases after anything that adds a timeline entry, so the timeline and lists reload. */
  readonly changes = signal(0);

  private readonly loads = new Subject<string>();

  constructor() {
    this.loads
      .pipe(
        tap(() => this.loading.set(true)),
        switchMap((id) =>
          this.api.get(id).pipe(
            catchError((e: unknown) => {
              this.loadError.set(e instanceof ApiError ? e : null);
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe((claim) => {
        this.loading.set(false);
        if (claim) {
          this.loadError.set(null);
          this.claimState.set(claim);
        }
      });
  }

  /** Loads a claim (route change). Clears the previous one so its data never shows under a new ID. */
  load(id: string): void {
    if (this.claimState()?.id !== id) this.claimState.set(null);
    this.loads.next(id);
  }

  /** Re-reads the current claim (after a conflict, or when child data changed its counts). */
  refresh(): void {
    const id = this.claimState()?.id;
    if (id) this.loads.next(id);
  }

  update(request: UpdateClaimRequest): Observable<ClaimDetail> {
    return this.write((c) => this.api.update(c.id, c.version, request));
  }

  transition(request: TransitionRequest): Observable<ClaimDetail> {
    return this.write((c) => this.api.transition(c.id, c.version, request));
  }

  assign(adjusterId: string): Observable<ClaimDetail> {
    return this.write((c) => this.api.assign(c.id, c.version, adjusterId));
  }

  /** A note, document or message was added: reload the timeline and the claim's counts. */
  childAdded(): void {
    this.changes.update((n) => n + 1);
    this.refresh();
  }

  private write(call: (claim: ClaimDetail) => Observable<ClaimDetail>): Observable<ClaimDetail> {
    const current = this.claimState();
    if (!current) return throwError(() => new Error('No claim loaded.'));
    return call(current).pipe(
      tap((updated) => {
        this.claimState.set(updated);
        this.changes.update((n) => n + 1);
      }),
      catchError((e: unknown) => {
        if (e instanceof ApiError && e.status === 409) this.refresh();
        return throwError(() => e);
      }),
    );
  }
}
