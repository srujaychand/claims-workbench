import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, linkedSignal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiError } from '../../core/api/api-error';
import { ClaimsApi } from '../../core/api/claims-api';
import { ReferenceApi } from '../../core/api/reference-api';
import { AuthService } from '../../core/auth/auth.service';
import { ClaimListItem } from '../../models/claim.models';
import { PagedResult } from '../../models/common.models';
import { ErrorBanner } from '../../shared/components/error-banner/error-banner';
import { PageHeader } from '../../shared/components/page-header/page-header';
import { PriorityTag } from '../../shared/components/priority-tag/priority-tag';
import { StatTile } from '../../shared/components/stat-tile/stat-tile';
import { StatusTag } from '../../shared/components/status-tag/status-tag';
import { Tag } from '../../shared/components/tag/tag';
import { MoneyPipe } from '../../shared/pipes/money.pipe';
import { CaseloadFilters } from './caseload-filters/caseload-filters';
import { CaseloadParams, PAGE_SIZE_OPTIONS, hasFilters, parseCaseloadQuery } from './caseload-query';

/**
 * Caseload: summary counts, filters, and a server-side filtered, sorted and paged claim table.
 * All state lives in the URL query, so refresh, back and shared links keep the view.
 * The API decides which claims the user sees (adjuster: own; supervisor: all).
 */
@Component({
  selector: 'pv-caseload-page',
  imports: [
    RouterLink,
    DatePipe,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatButtonModule,
    MatIconModule,
    PageHeader,
    StatTile,
    StatusTag,
    PriorityTag,
    Tag,
    ErrorBanner,
    MoneyPipe,
    CaseloadFilters,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './caseload-page.html',
  styleUrl: './caseload-page.scss',
})
export class CaseloadPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly claimsApi = inject(ClaimsApi);
  private readonly referenceApi = inject(ReferenceApi);
  protected readonly auth = inject(AuthService);

  protected readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  protected readonly title = computed(() => (this.auth.isSupervisor() ? 'All claims' : 'My caseload'));
  /** The summary is an overview, not a count of the table (contract §5.2: only assignedTo applies). */
  protected readonly overviewHint = computed(() =>
    this.auth.isSupervisor()
      ? "Follows the Adjuster filter only; other filters don't change these counts"
      : "All your claims; filters don't change these counts",
  );

  private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });
  protected readonly query = computed(() => parseCaseloadQuery(this.params(), this.auth.isSupervisor()));
  protected readonly filtered = computed(() => hasFilters(this.query()));

  protected readonly claims = rxResource({
    params: () => this.query(),
    stream: ({ params }) => this.claimsApi.list(params),
  });
  /**
   * The summary depends on assignedTo only. A separate string signal only notifies when the value really
   * changes, so other filters, sort and paging don't refetch it. (Building the params object straight
   * from query() would make a new object on every change and reload each time.)
   */
  private readonly summaryAssignedTo = computed(() => this.query().assignedTo ?? '');
  protected readonly summary = rxResource({
    params: () => ({ assignedTo: this.summaryAssignedTo() || undefined }),
    stream: ({ params }) => this.claimsApi.summary(params.assignedTo),
  });
  protected readonly adjusters = rxResource({
    params: () => (this.auth.isSupervisor() ? true : undefined), // adjusters get 403 here
    stream: () => this.referenceApi.adjusters(),
  });

  /** Keeps the previous page on screen while the next one loads, instead of flashing empty. */
  protected readonly page = linkedSignal<ClaimPage | undefined, ClaimPage | undefined>({
    source: () => this.claims.value(),
    computation: (next, previous) => next ?? previous?.value,
  });

  protected readonly error = computed(() => toApiError(this.claims.error()) ?? toApiError(this.summary.error()));

  protected readonly columns = computed(() => [
    'claimNumber',
    'claimant',
    'status',
    'priority',
    ...(this.auth.isSupervisor() ? ['adjuster'] : []),
    'slaDueDate',
    'estimatedAmount',
    'unread',
  ]);

  protected readonly sortActive = computed(() => this.query().sort!.replace(/^-/, ''));
  protected readonly sortDirection = computed(() => (this.query().sort!.startsWith('-') ? 'desc' : 'asc'));

  /** Summary tiles that double as quick filters. */
  protected readonly overdueSelected = computed(() => !!this.query().slaOverdue);
  protected readonly awaitingInfoSelected = computed(() => {
    const status = this.query().status;
    return status?.length === 1 && status[0] === 'AwaitingInfo';
  });

  protected update(changes: CaseloadParams, resetPage = true): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: resetPage ? { ...changes, page: null } : changes,
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  protected onSort(sort: Sort): void {
    this.update({ sort: sort.direction === 'desc' ? `-${sort.active}` : sort.active });
  }

  protected onPage(event: PageEvent): void {
    this.update({ page: String(event.pageIndex + 1), pageSize: String(event.pageSize) }, false);
  }

  protected toggleOverdue(): void {
    this.update({ slaOverdue: this.overdueSelected() ? null : 'true' });
  }

  protected toggleAwaitingInfo(): void {
    this.update({ status: this.awaitingInfoSelected() ? null : ['AwaitingInfo'] });
  }

  protected retry(): void {
    this.claims.reload();
    this.summary.reload();
  }
}

type ClaimPage = PagedResult<ClaimListItem>;

function toApiError(error: unknown): ApiError | null {
  return error instanceof ApiError ? error : null;
}
