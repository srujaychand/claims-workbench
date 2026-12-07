import { ChangeDetectionStrategy, Component, computed, effect, input, output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { debounceTime, distinctUntilChanged, map } from 'rxjs';
import { CLAIM_STATUSES, ClaimListQuery, LOSS_TYPES, MARKETS, PRIORITIES } from '../../../models/claim.models';
import { Adjuster } from '../../../models/reference.models';
import { EnumLabelPipe } from '../../../shared/pipes/enum-label.pipe';
import { CaseloadParams, hasFilters } from '../caseload-query';

/** Filter bar for the caseload. Emits URL parameter changes; the page owns the state (in the URL). */
@Component({
  selector: 'pv-caseload-filters',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSlideToggleModule,
    MatButtonModule,
    MatIconModule,
    EnumLabelPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './caseload-filters.html',
  styleUrl: './caseload-filters.scss',
})
export class CaseloadFilters {
  readonly query = input.required<ClaimListQuery>();
  readonly isSupervisor = input(false);
  /** Supervisor only; empty for adjusters. */
  readonly adjusters = input<Adjuster[]>([]);
  readonly changed = output<CaseloadParams>();

  protected readonly statuses = CLAIM_STATUSES;
  protected readonly markets = MARKETS;
  protected readonly priorities = PRIORITIES;
  protected readonly lossTypes = LOSS_TYPES;
  protected readonly filtered = computed(() => hasFilters(this.query()));

  protected readonly search = new FormControl('', { nonNullable: true });

  constructor() {
    this.search.valueChanges
      .pipe(
        map((v) => v.trim()),
        debounceTime(300),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe((value) => this.changed.emit({ search: value || null }));

    // Keep the box in step with the URL (back button, "Clear filters").
    effect(() => {
      const fromUrl = this.query().search ?? '';
      if (this.search.value.trim() !== fromUrl) this.search.setValue(fromUrl, { emitEvent: false });
    });
  }

  protected set(key: keyof CaseloadParams, value: string | string[] | null | undefined): void {
    const empty = value === undefined || value === null || value === '' || (Array.isArray(value) && value.length === 0);
    this.changed.emit({ [key]: empty ? null : value });
  }

  protected clear(): void {
    this.changed.emit({
      status: null,
      market: null,
      priority: null,
      lossType: null,
      slaOverdue: null,
      assignedTo: null,
      search: null,
    });
  }
}
