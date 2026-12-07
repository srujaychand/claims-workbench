import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ApiError } from '../../../core/api/api-error';
import { MessagesApi } from '../../../core/api/messages-api';
import { ReferenceApi } from '../../../core/api/reference-api';
import { ClaimDetail } from '../../../models/claim.models';
import { ErrorBanner } from '../../../shared/components/error-banner/error-banner';
import { Tag } from '../../../shared/components/tag/tag';
import { ClaimDetailStore } from '../claim-detail-store';
import { notBlank } from '../claim-form-rules';

/**
 * Conversation with partner repairers (oldest first) and a form to send one (synchronous: Sent at once).
 * Opening the tab marks unread replies as read; they keep their "New" label until the next visit.
 */
@Component({
  selector: 'pv-claim-messages',
  imports: [DatePipe, ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, ErrorBanner, Tag],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './claim-messages.html',
  styleUrl: './claim-messages.scss',
})
export class ClaimMessages {
  readonly claim = input.required<ClaimDetail>();
  private readonly api = inject(MessagesApi);
  private readonly referenceApi = inject(ReferenceApi);
  private readonly store = inject(ClaimDetailStore);

  private readonly claimId = computed(() => this.claim().id);
  protected readonly messages = rxResource({
    params: () => ({ id: this.claimId(), changes: this.store.changes() }),
    stream: ({ params }) => this.api.list(params.id),
  });
  /** Only repairers in the claim's market can be messaged (the API checks this too). */
  protected readonly repairers = rxResource({
    params: () => this.claim().market,
    stream: ({ params }) => this.referenceApi.repairers(params),
  });
  protected readonly loadError = computed(
    () => ((this.messages.error() ?? this.repairers.error()) as ApiError | undefined) ?? null,
  );

  protected readonly form = inject(FormBuilder).nonNullable.group({
    repairerId: ['', Validators.required],
    body: ['', [Validators.required, notBlank, Validators.maxLength(4000)]],
  });
  protected readonly sending = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  private markedRead = false;

  constructor() {
    effect(() => {
      const messages = this.messages.value();
      if (!messages) return;
      untracked(() => {
        // Default the recipient to whoever the conversation was last with.
        if (!this.form.controls.repairerId.value && messages.length) {
          this.form.controls.repairerId.setValue(messages[messages.length - 1].repairer.id);
        }
        // Mark replies as read once they've been shown, then refresh the claim's unread count.
        if (!this.markedRead && messages.some((m) => m.direction === 'Inbound' && !m.readAt)) {
          this.markedRead = true;
          this.api.markRead(this.claimId()).subscribe({ next: () => this.store.refresh() });
        }
      });
    });
  }

  protected send(formDir: FormGroupDirective): void {
    if (this.form.invalid || this.sending()) {
      this.form.markAllAsTouched();
      return;
    }
    this.sending.set(true);
    this.error.set(null);
    const { repairerId, body } = this.form.getRawValue();
    this.api.send(this.claimId(), repairerId, body.trim()).subscribe({
      next: () => {
        this.sending.set(false);
        // Clear "submitted" (no red empty box) but keep the chosen repairer for the next message.
        formDir.resetForm({ repairerId, body: '' });
        this.store.childAdded();
      },
      error: (e: unknown) => {
        this.sending.set(false);
        this.error.set(e instanceof ApiError ? e : null);
      },
    });
  }
}
