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
  template: `
    @if (error(); as e) {
      <div class="banner" role="alert">
        <mat-icon class="icon" aria-hidden="true">error</mat-icon>
        <div class="text">
          <p class="message">{{ e.message }}</p>
          @if (e.traceId) {
            <p class="reference">Reference: <code>{{ e.traceId }}</code></p>
          }
        </div>
      </div>
    }
  `,
  styles: `
    .banner {
      display: flex;
      gap: var(--pv-space-3);
      padding: var(--pv-space-3) var(--pv-space-4);
      border-radius: var(--pv-radius-md);
      border-left: var(--pv-space-1) solid var(--pv-color-danger);
      background: var(--pv-color-danger-surface);
      color: var(--pv-color-ink);
    }
    .icon {
      color: var(--pv-color-danger);
      flex: none;
    }
    .text {
      min-width: 0;
    }
    .message {
      margin: 0;
      font-weight: var(--pv-font-weight-medium);
    }
    .reference {
      margin: var(--pv-space-1) 0 0;
      font-size: var(--pv-font-size-sm);
      color: var(--pv-color-text-muted);
      overflow-wrap: anywhere;
    }
  `,
})
export class ErrorBanner {
  readonly error = input<ApiError | null>(null);
}
