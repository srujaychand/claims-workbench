import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ApiError } from '../../../core/api/api-error';
import { ReferenceApi } from '../../../core/api/reference-api';
import { ErrorBanner } from '../../../shared/components/error-banner/error-banner';
import { ClaimDetailStore } from '../claim-detail-store';

export interface AssignDialogData {
  store: ClaimDetailStore;
}

/** Supervisor only: assign or reassign the claim. The API checks the role and the adjuster's markets. */
@Component({
  selector: 'pv-assign-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatSelectModule, MatButtonModule, ErrorBanner],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './assign-dialog.html',
  styleUrl: './assign-dialog.scss',
})
export class AssignDialog {
  private readonly store = inject<AssignDialogData>(MAT_DIALOG_DATA).store;
  private readonly dialogRef = inject(MatDialogRef<AssignDialog>);
  private readonly snackBar = inject(MatSnackBar);
  private readonly referenceApi = inject(ReferenceApi);

  protected readonly claim = this.store.claim;
  private readonly adjusters = rxResource({ stream: () => this.referenceApi.adjusters() });

  /** Mirrors the API's check (an adjuster must cover the claim's market) so invalid choices aren't offered. */
  protected readonly options = computed(() => {
    const market = this.claim()?.market;
    return (this.adjusters.value() ?? []).filter((a) => market && a.markets.includes(market));
  });
  protected readonly loadError = computed(() => (this.adjusters.error() instanceof ApiError ? (this.adjusters.error() as ApiError) : null));

  // A FormGroup bound with [formGroup], so (ngSubmit) is Angular's (a bare <form> would do a native submit).
  protected readonly form = new FormGroup({
    adjuster: new FormControl(this.claim()?.assignedAdjuster?.id ?? '', { nonNullable: true, validators: Validators.required }),
  });
  protected readonly adjuster = this.form.controls.adjuster;
  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly conflict = signal(false);

  protected submit(): void {
    if (this.adjuster.invalid || this.submitting()) {
      this.adjuster.markAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    this.conflict.set(false);

    this.store.assign(this.adjuster.value).subscribe({
      next: (claim) => {
        this.snackBar.open(`Assigned to ${claim.assignedAdjuster?.name}.`, undefined, { duration: 3000 });
        this.dialogRef.close(true);
      },
      error: (e: unknown) => {
        this.submitting.set(false);
        if (!(e instanceof ApiError)) return;
        this.conflict.set(e.status === 409);
        this.error.set(e.status === 409 ? null : e);
      },
    });
  }
}
