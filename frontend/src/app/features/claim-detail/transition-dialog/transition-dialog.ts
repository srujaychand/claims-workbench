import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ApiError } from '../../../core/api/api-error';
import { ClaimStatus, TransitionRequest } from '../../../models/claim.models';
import { ErrorBanner } from '../../../shared/components/error-banner/error-banner';
import { enumLabel } from '../../../shared/pipes/enum-label.pipe';
import { MoneyPipe } from '../../../shared/pipes/money.pipe';
import { ClaimDetailStore } from '../claim-detail-store';
import { applyServerErrors, approvedAmountRequiredFor, emptyToNull, maxTwoDecimals, reasonRequiredFor } from '../claim-form-rules';

export interface TransitionDialogData {
  toStatus: ClaimStatus;
  store: ClaimDetailStore;
}

/**
 * Confirms a status change, asking for a reason or approved amount where the API requires one.
 * Stays open on errors so nothing typed is lost; after a 409 the claim is reloaded and the user can
 * confirm again (if the move is still allowed).
 */
@Component({
  selector: 'pv-transition-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatButtonModule, ErrorBanner, MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './transition-dialog.html',
  styleUrl: './transition-dialog.scss',
})
export class TransitionDialog {
  private readonly data = inject<TransitionDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<TransitionDialog>);
  private readonly snackBar = inject(MatSnackBar);
  private readonly store = this.data.store;

  protected readonly toStatus = this.data.toStatus;
  protected readonly toLabel = enumLabel(this.toStatus);
  protected readonly claim = this.store.claim;
  protected readonly needsReason = reasonRequiredFor(this.toStatus);
  protected readonly needsAmount = approvedAmountRequiredFor(this.toStatus);
  /** Re-checked against the latest claim (it may have changed after a conflict). */
  protected readonly stillAllowed = computed(() => this.claim()?.allowedTransitions.includes(this.toStatus) ?? false);

  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly conflict = signal(false);

  protected readonly form = inject(NonNullableFormBuilder).group({
    reason: ['', [Validators.maxLength(1000), ...(this.needsReason ? [Validators.required] : [])]],
    approvedAmount: [
      null as number | null,
      this.needsAmount
        ? [Validators.required, Validators.min(0.01), Validators.max(this.claim()?.policy.coverageLimit.amount ?? Number.MAX_VALUE), maxTwoDecimals]
        : [],
    ],
  });

  protected submit(): void {
    if (this.form.invalid || this.submitting() || !this.stillAllowed()) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    this.conflict.set(false);

    const v = this.form.getRawValue();
    const request: TransitionRequest = {
      toStatus: this.toStatus,
      reason: emptyToNull(v.reason) ?? undefined,
      approvedAmount: this.needsAmount ? Number(v.approvedAmount) : undefined,
    };

    this.store.transition(request).subscribe({
      next: () => {
        this.snackBar.open(`Status changed to ${this.toLabel}.`, undefined, { duration: 3000 });
        this.dialogRef.close(true);
      },
      error: (e: unknown) => {
        this.submitting.set(false);
        if (!(e instanceof ApiError)) return;
        this.conflict.set(e.status === 409);
        this.error.set(e.status === 409 ? null : e);
        if (e.status === 400) applyServerErrors(this.form.controls, e.fieldErrors);
      },
    });
  }
}
