import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Page title with an optional subtitle; projected content (buttons, chips) sits on the right. */
@Component({
  selector: 'pv-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="titles">
      <h1 class="title">{{ title() }}</h1>
      @if (subtitle()) {
        <p class="subtitle">{{ subtitle() }}</p>
      }
    </div>
    <div class="actions"><ng-content /></div>
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-end;
      justify-content: space-between;
      gap: var(--pv-space-4);
      margin-bottom: var(--pv-space-5);
    }
    .title {
      margin: 0;
      font-size: var(--pv-font-size-xl);
      font-weight: var(--pv-font-weight-medium);
      color: var(--pv-color-ink);
    }
    .subtitle {
      margin: var(--pv-space-1) 0 0;
      color: var(--pv-color-text-muted);
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--pv-space-2);
    }
  `,
})
export class PageHeader {
  readonly title = input.required<string>();
  readonly subtitle = input<string>();
}
