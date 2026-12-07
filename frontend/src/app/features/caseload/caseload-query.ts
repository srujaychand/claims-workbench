import { ParamMap } from '@angular/router';
import {
  CLAIM_SORT_FIELDS,
  CLAIM_STATUSES,
  ClaimListQuery,
  LOSS_TYPES,
  MARKETS,
  PRIORITIES,
} from '../../models/claim.models';

export const DEFAULT_SORT = 'slaDueDate';
export const PAGE_SIZE_OPTIONS = [10, 20, 50, 100];
export const DEFAULT_PAGE_SIZE = 20;

/** URL query parameters the caseload page owns; null removes a parameter. */
export type CaseloadParams = Partial<
  Record<'status' | 'market' | 'priority' | 'lossType' | 'slaOverdue' | 'assignedTo' | 'search' | 'sort' | 'page' | 'pageSize', string | string[] | null>
>;

/**
 * Reads the caseload query from the URL. Unknown values are dropped rather than sent, so a hand-edited
 * URL can't produce a 400. `assignedTo` is only read for supervisors (the API ignores it for adjusters).
 */
export function parseCaseloadQuery(params: ParamMap, isSupervisor: boolean): ClaimListQuery {
  const page = Number(params.get('page'));
  const pageSize = Number(params.get('pageSize'));
  const sort = params.get('sort') ?? DEFAULT_SORT;
  const search = params.get('search')?.trim();

  return {
    status: only(params.getAll('status'), CLAIM_STATUSES),
    market: only(params.getAll('market'), MARKETS),
    priority: only(params.getAll('priority'), PRIORITIES),
    lossType: only([params.get('lossType') ?? ''], LOSS_TYPES)?.[0],
    slaOverdue: params.get('slaOverdue') === 'true' ? true : undefined,
    assignedTo: isSupervisor ? (params.get('assignedTo') ?? undefined) : undefined,
    search: search || undefined,
    sort: (CLAIM_SORT_FIELDS as readonly string[]).includes(sort.replace(/^-/, '')) ? sort : DEFAULT_SORT,
    page: Number.isInteger(page) && page >= 1 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(pageSize) ? pageSize : DEFAULT_PAGE_SIZE,
  };
}

/** True when any filter (not sort or paging) is set. */
export function hasFilters(query: ClaimListQuery): boolean {
  return !!(
    query.status?.length ||
    query.market?.length ||
    query.priority?.length ||
    query.lossType ||
    query.slaOverdue ||
    query.assignedTo ||
    query.search
  );
}

function only<T extends string>(values: string[], allowed: readonly T[]): T[] | undefined {
  const kept = values.filter((v): v is T => (allowed as readonly string[]).includes(v));
  return kept.length ? kept : undefined;
}
