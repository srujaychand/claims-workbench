import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ApiError } from '../../../core/api/api-error';
import { CLAIMANT_TYPES, ClaimDetail, ClaimantType, PRIORITIES, Priority, UpdateClaimRequest } from '../../../models/claim.models';
import { ErrorBanner } from '../../../shared/components/error-banner/error-banner';
import { SectionCard } from '../../../shared/components/section-card/section-card';
import { EnumLabelPipe } from '../../../shared/pipes/enum-label.pipe';
import { ClaimDetailStore } from '../claim-detail-store';
import { applyServerErrors, emptyToNull, maxTwoDecimals, notBlank, notInFuture, todayIso } from '../claim-form-rules';

interface FormValue {
  lossDate: string;
  lossLocation: string;
  lossDescription: string;
  priority: Priority;
  estimatedAmount: number | null;
  claimantName: string;
  claimantType: ClaimantType;
  claimantEmail: string;
  claimantPhone: string;
  vehicleRegistration: string;
  propertyAddress: string;
}

const FIELD_LABELS: Record<keyof FormValue, string> = {
  lossDate: 'loss date',
  lossLocation: 'location',
  lossDescription: 'description',
  priority: 'priority',
  estimatedAmount: 'estimated amount',
  claimantName: 'claimant name',
  claimantType: 'claimant type',
  claimantEmail: 'email',
  claimantPhone: 'phone',
  vehicleRegistration: 'vehicle registration',
  propertyAddress: 'property address',
};

/**
 * Edits the claim's details (PUT with If-Match). Validation mirrors the API; the API stays authoritative.
 * On a version conflict the latest claim is loaded but the user's edits stay in the form (CLAUDE.md §9).
 */
@Component({
  selector: 'pv-claim-details-form',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, SectionCard, ErrorBanner, EnumLabelPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './claim-details-form.html',
  styleUrl: './claim-details-form.scss',
})
export class ClaimDetailsForm {
  readonly claim = input.required<ClaimDetail>();
  private readonly store = inject(ClaimDetailStore);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly priorities = PRIORITIES;
  protected readonly claimantTypes = CLAIMANT_TYPES;
  protected readonly today = todayIso();
  protected readonly isMotor = computed(() => this.claim().lossType === 'Motor');

  protected readonly saving = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  /** After a 409: labels of the fields the user changed, kept on top of the reloaded claim. */
  protected readonly conflict = signal<string[] | null>(null);
  /** The user's changed fields, waiting to be re-applied once the latest claim arrives. */
  private pendingEdits: Partial<FormValue> | null = null;

  protected readonly form = inject(NonNullableFormBuilder).group({
    lossDate: ['', [Validators.required, notInFuture]],
    lossLocation: ['', [Validators.required, notBlank, Validators.maxLength(300)]],
    lossDescription: ['', [Validators.required, notBlank, Validators.maxLength(4000)]],
    priority: ['Medium' as Priority, Validators.required],
    estimatedAmount: [0 as number | null, [Validators.required, Validators.min(0), maxTwoDecimals]],
    claimantName: ['', [Validators.required, notBlank, Validators.maxLength(200)]],
    claimantType: ['Policyholder' as ClaimantType, Validators.required],
    claimantEmail: ['', [Validators.email, Validators.maxLength(254)]],
    claimantPhone: ['', Validators.maxLength(40)],
    vehicleRegistration: ['', Validators.maxLength(20)],
    propertyAddress: ['', Validators.maxLength(300)],
  });

  constructor() {
    // Load the claim into the form, unless the user has unsaved edits (never overwrite them silently).
    // After a conflict: take the latest claim, then put back only the fields the user changed, so fields
    // they didn't touch show the other person's values and a second save can't quietly undo them.
    effect(() => {
      const claim = this.claim();
      untracked(() => {
        if (this.pendingEdits) {
          const edits = this.pendingEdits;
          this.pendingEdits = null;
          this.resetTo(claim);
          for (const [key, value] of Object.entries(edits)) {
            const control = this.form.get(key);
            control?.setValue(value);
            control?.markAsDirty();
          }
        } else if (!this.form.dirty) {
          this.resetTo(claim);
        }
      });
    });

    // Contract §5.2: registration is required for Motor, the address for Property.
    effect(() => {
      const motor = this.isMotor();
      untracked(() => {
        const { vehicleRegistration, propertyAddress } = this.form.controls;
        const required = [Validators.required, notBlank];
        (motor ? vehicleRegistration : propertyAddress).addValidators(required);
        (motor ? propertyAddress : vehicleRegistration).removeValidators(required);
        vehicleRegistration.updateValueAndValidity();
        propertyAddress.updateValueAndValidity();
      });
    });
  }

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.error.set(null);

    this.store.update(this.toRequest()).subscribe({
      next: (updated) => {
        this.saving.set(false);
        this.conflict.set(null);
        this.resetTo(updated);
        this.snackBar.open('Claim details saved.', undefined, { duration: 3000 });
      },
      error: (e: unknown) => {
        this.saving.set(false);
        if (!(e instanceof ApiError)) return;
        if (e.status === 409) {
          // The store is reloading the claim; the effect above re-applies these edits on top of it.
          this.pendingEdits = this.changedValues();
          this.conflict.set(Object.keys(this.pendingEdits).map((k) => FIELD_LABELS[k as keyof FormValue]));
          this.error.set(null);
          return;
        }
        this.error.set(e);
        if (e.status === 400) applyServerErrors(this.form.controls, e.fieldErrors);
      },
    });
  }

  /** Back to the claim as last loaded (also the "discard my changes" action after a conflict). */
  protected discard(): void {
    this.pendingEdits = null;
    this.conflict.set(null);
    this.error.set(null);
    this.resetTo(this.claim());
  }

  /** Values of the fields the user has changed (dirty controls) since the claim was loaded. */
  private changedValues(): Partial<FormValue> {
    const raw = this.form.getRawValue();
    const changed: Partial<FormValue> = {};
    for (const key of Object.keys(this.form.controls) as (keyof FormValue)[]) {
      if (this.form.controls[key].dirty) (changed as Record<string, unknown>)[key] = raw[key];
    }
    return changed;
  }

  private resetTo(claim: ClaimDetail): void {
    this.form.reset({
      lossDate: claim.lossDate,
      lossLocation: claim.lossLocation,
      lossDescription: claim.lossDescription,
      priority: claim.priority,
      estimatedAmount: claim.estimatedAmount.amount,
      claimantName: claim.claimantName,
      claimantType: claim.claimantType,
      claimantEmail: claim.claimantEmail ?? '',
      claimantPhone: claim.claimantPhone ?? '',
      vehicleRegistration: claim.vehicleRegistration ?? '',
      propertyAddress: claim.propertyAddress ?? '',
    });
  }

  private toRequest(): UpdateClaimRequest {
    const v = this.form.getRawValue();
    const motor = this.isMotor();
    return {
      lossDate: v.lossDate,
      lossLocation: v.lossLocation.trim(),
      lossDescription: v.lossDescription.trim(),
      priority: v.priority,
      estimatedAmount: Number(v.estimatedAmount),
      claimantName: v.claimantName.trim(),
      claimantType: v.claimantType,
      claimantEmail: emptyToNull(v.claimantEmail),
      claimantPhone: emptyToNull(v.claimantPhone),
      // The field for the other loss type must be empty (contract §5.2).
      vehicleRegistration: motor ? emptyToNull(v.vehicleRegistration) : null,
      propertyAddress: motor ? null : emptyToNull(v.propertyAddress),
    };
  }
}
