import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ClaimStatus } from '../../../models/claim.models';
import { EnumLabelPipe } from '../../pipes/enum-label.pipe';
import { Tag, TagTone } from '../tag/tag';

// Presentation only: which colour each status is shown in. What a status allows is the API's business.
const STATUS_TONES: Record<ClaimStatus, TagTone> = {
  New: 'neutral',
  Assigned: 'brand',
  UnderReview: 'brand',
  AwaitingInfo: 'warning',
  Approved: 'success',
  Declined: 'danger',
  Settled: 'success',
  Closed: 'muted',
};

@Component({
  selector: 'pv-status-tag',
  imports: [Tag, EnumLabelPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<pv-tag [tone]="tone()">{{ status() | enumLabel }}</pv-tag>',
})
export class StatusTag {
  readonly status = input.required<ClaimStatus>();
  protected readonly tone = computed(() => STATUS_TONES[this.status()]);
}
