import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TagTone } from '../tag/tag';

/**
 * A count with a label (caseload summary). When `selectable`, it is a toggle button that shows its
 * pressed state; otherwise it is plain text.
 */
@Component({
  selector: 'pv-stat-tile',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './stat-tile.html',
  styleUrl: './stat-tile.scss',
})
export class StatTile {
  readonly label = input.required<string>();
  readonly value = input<number | null>(null);
  readonly tone = input<TagTone>('neutral');
  readonly selectable = input(false);
  readonly selected = input(false);
  readonly toggled = output<void>();
}
