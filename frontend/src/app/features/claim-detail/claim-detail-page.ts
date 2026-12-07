import { ChangeDetectionStrategy, Component, effect, inject, input, untracked } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink } from '@angular/router';
import { ErrorBanner } from '../../shared/components/error-banner/error-banner';
import { ClaimDetailsForm } from './claim-details-form/claim-details-form';
import { ClaimDetailStore } from './claim-detail-store';
import { ClaimDocuments } from './claim-documents/claim-documents';
import { ClaimHeader } from './claim-header/claim-header';
import { ClaimMessages } from './claim-messages/claim-messages';
import { ClaimTimeline } from './claim-timeline/claim-timeline';
import { PolicySnapshotCard } from './policy-snapshot/policy-snapshot';

/** Claim detail: header and actions, details form, policy snapshot, and the timeline/documents/messages tabs. */
@Component({
  selector: 'pv-claim-detail-page',
  imports: [
    RouterLink,
    MatIconModule,
    MatProgressBarModule,
    MatTabsModule,
    ErrorBanner,
    ClaimHeader,
    ClaimDetailsForm,
    PolicySnapshotCard,
    ClaimTimeline,
    ClaimDocuments,
    ClaimMessages,
  ],
  providers: [ClaimDetailStore],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './claim-detail-page.html',
  styleUrl: './claim-detail-page.scss',
})
export class ClaimDetailPage {
  /** Route parameter, bound by withComponentInputBinding(). */
  readonly id = input.required<string>();
  protected readonly store = inject(ClaimDetailStore);

  constructor() {
    // Track only the route ID. load() reads the claim signal; without untracked, every loaded claim
    // re-ran this effect and reloaded it again, in an endless loop.
    effect(() => {
      const id = this.id();
      untracked(() => this.store.load(id));
    });
  }
}
