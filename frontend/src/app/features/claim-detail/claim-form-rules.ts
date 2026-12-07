import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { ClaimStatus } from '../../models/claim.models';

// Client-side copies of backend validation rules, for instant form feedback only. The API stays
// authoritative and re-checks everything (CLAUDE.md §9). Which transitions are allowed is NOT here:
// that always comes from the claim's allowedTransitions.

/** Contract §5.2: a reason is required for these target statuses. */
export function reasonRequiredFor(status: ClaimStatus): boolean {
  return status === 'AwaitingInfo' || status === 'Declined';
}

/** Contract §5.2: an approved amount is required for (and only for) this target status. */
export function approvedAmountRequiredFor(status: ClaimStatus): boolean {
  return status === 'Approved';
}

/** Today in the user's time zone as YYYY-MM-DD (for date inputs' max). */
export function todayIso(): string {
  const now = new Date();
  const local = new Date(now.getTime() - now.getTimezoneOffset() * 60_000);
  return local.toISOString().slice(0, 10);
}

/** Date (YYYY-MM-DD) not after today. */
export const notInFuture: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  typeof control.value === 'string' && control.value > todayIso() ? { future: true } : null;

/** At most 2 decimal places (money). */
export const maxTwoDecimals: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const value = control.value;
  if (value === null || value === undefined || value === '') return null;
  return Math.round(Number(value) * 100) / 100 === Number(value) ? null : { decimals: true };
};

/** Trimmed text must not be empty (the API trims and rejects blank). */
export const notBlank: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  typeof control.value === 'string' && control.value.trim() === '' ? { required: true } : null;

/** Empty or whitespace-only optional text becomes null, as the API stores it. */
export function emptyToNull(value: string | null | undefined): string | null {
  const trimmed = value?.trim() ?? '';
  return trimmed === '' ? null : trimmed;
}

/** Puts the API's field errors (400) on matching controls, keyed by camelCase field name. */
export function applyServerErrors(controls: Record<string, AbstractControl>, errors: Record<string, string[]>): void {
  for (const [field, messages] of Object.entries(errors)) {
    const control = controls[field];
    if (control && messages.length) {
      control.setErrors({ ...control.errors, server: messages[0] });
      control.markAsTouched();
    }
  }
}
