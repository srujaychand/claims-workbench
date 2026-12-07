import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Priority } from '../../../models/claim.models';
import { Tag, TagTone } from '../tag/tag';

const PRIORITY_TONES: Record<Priority, TagTone> = {
  Urgent: 'danger',
  High: 'warning',
  Medium: 'neutral',
  Low: 'muted',
};

@Component({
  selector: 'pv-priority-tag',
  imports: [Tag],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<pv-tag [tone]="tone()">{{ priority() }}</pv-tag>',
})
export class PriorityTag {
  readonly priority = input.required<Priority>();
  protected readonly tone = computed(() => PRIORITY_TONES[this.priority()]);
}
