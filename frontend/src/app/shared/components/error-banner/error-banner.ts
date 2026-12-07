import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { ApiError } from '../../../core/api/api-error';

/**
 * Shows an API error the same way everywhere: the friendly message and, when known, the trace ID as
 * "Reference: …" so the user can quote it to support (CLAUDE.md §8a). Renders nothing for null.
 */
@Component({
  selector: 'pv-error-banner',
  imports: [MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './error-banner.html',
  styleUrl: './error-banner.scss',
})
export class ErrorBanner {
  readonly error = input<ApiError | null>(null);
}
