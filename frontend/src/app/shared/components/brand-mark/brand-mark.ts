import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** The product name with the cyan accent bar. `inverse` is for dark backgrounds (the toolbar). */
@Component({
  selector: 'pv-brand-mark',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class.inverse]': 'inverse()' },
  templateUrl: './brand-mark.html',
  styleUrl: './brand-mark.scss',
})
export class BrandMark {
  readonly inverse = input(false);
}
