import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Page title with an optional subtitle; projected content (buttons, chips) sits on the right. */
@Component({
  selector: 'pv-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './page-header.html',
  styleUrl: './page-header.scss',
})
export class PageHeader {
  readonly title = input.required<string>();
  readonly subtitle = input<string>();
}
