import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { ActivitiesApi } from '../../../core/api/activities-api';
import { ApiError } from '../../../core/api/api-error';
import { ActivityType } from '../../../models/activity.models';
import { ErrorBanner } from '../../../shared/components/error-banner/error-banner';
import { ClaimDetailStore } from '../claim-detail-store';
import { notBlank } from '../claim-form-rules';

const ICONS: Record<ActivityType, string> = {
  Created: 'add_circle',
  Assigned: 'person',
  StatusChanged: 'swap_horiz',
  ClaimUpdated: 'edit',
  NoteAdded: 'sticky_note_2',
  DocumentUploaded: 'attach_file',
  MessageSent: 'outgoing_mail',
  MessageReceived: 'mark_email_unread',
};

/** The claim's activity timeline (newest first), with a box for adding notes. Activities are append-only. */
@Component({
  selector: 'pv-claim-timeline',
  imports: [DatePipe, ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, ErrorBanner],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './claim-timeline.html',
  styleUrl: './claim-timeline.scss',
})
export class ClaimTimeline {
  readonly claimId = input.required<string>();
  private readonly api = inject(ActivitiesApi);
  private readonly store = inject(ClaimDetailStore);

  protected readonly icons = ICONS;
  protected readonly activities = rxResource({
    params: () => ({ id: this.claimId(), changes: this.store.changes() }),
    stream: ({ params }) => this.api.list(params.id),
  });
  protected readonly loadError = computed(() => (this.activities.error() as ApiError | undefined) ?? null);

  // A FormGroup bound with [formGroup], so (ngSubmit) is Angular's (a bare <form> would do a native submit).
  protected readonly form = new FormGroup({
    note: new FormControl('', { nonNullable: true, validators: [Validators.required, notBlank, Validators.maxLength(2000)] }),
  });
  protected readonly note = this.form.controls.note;
  protected readonly saving = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  /** `formDir.resetForm()` also clears "submitted", so the emptied box doesn't show as an error. */
  protected addNote(formDir: FormGroupDirective): void {
    if (this.note.invalid || this.saving()) {
      this.note.markAsTouched();
      return;
    }
    this.saving.set(true);
    this.error.set(null);
    this.api.addNote(this.claimId(), this.note.value.trim()).subscribe({
      next: () => {
        this.saving.set(false);
        formDir.resetForm();
        this.store.childAdded();
      },
      error: (e: unknown) => {
        this.saving.set(false);
        this.error.set(e instanceof ApiError ? e : null);
      },
    });
  }
}
