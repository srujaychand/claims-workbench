import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** White card with a heading; projected `[actions]` content sits on the right of the heading. */
@Component({
  selector: 'pv-section-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './section-card.html',
  styleUrl: './section-card.scss',
})
export class SectionCard {
  readonly heading = input.required<string>();
}
