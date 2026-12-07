import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** The product name with the cyan accent bar. `inverse` is for dark backgrounds (the toolbar). */
@Component({
  selector: 'pv-brand-mark',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class.inverse]': 'inverse()' },
  template: `
    <span class="bar" aria-hidden="true"></span>
    <span class="name">ProtectYou</span>
    <span class="product">Claims Workbench</span>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: var(--pv-space-2);
      color: var(--pv-color-ink);
      white-space: nowrap;
    }
    :host(.inverse) {
      color: var(--pv-color-white);
    }
    .bar {
      width: var(--pv-space-1);
      height: var(--pv-space-5);
      border-radius: var(--pv-radius-sm);
      background: var(--pv-color-accent);
    }
    .name {
      font-size: var(--pv-font-size-lg);
      font-weight: var(--pv-font-weight-bold);
    }
    .product {
      font-size: var(--pv-font-size-lg);
      font-weight: var(--pv-font-weight-medium);
      opacity: 0.85;
    }
  `,
})
export class BrandMark {
  readonly inverse = input(false);
}
