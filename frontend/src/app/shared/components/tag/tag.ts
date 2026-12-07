import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Colour family of a tag; each maps to token pairs (text on tinted surface), all ≥ 4.5:1 contrast. */
export type TagTone = 'neutral' | 'brand' | 'warning' | 'success' | 'danger' | 'muted';

/** Small rounded label. Status and priority tags build on this. */
@Component({
  selector: 'pv-tag',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.data-tone]': 'tone()' },
  template: '<ng-content />',
  styleUrl: './tag.scss',
})
export class Tag {
  readonly tone = input<TagTone>('neutral');
}
