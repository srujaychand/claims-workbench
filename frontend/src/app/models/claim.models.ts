// Claim shapes and enums from docs/api-contract.md §3–§5.2. Must match the contract exactly.
import { Money, UserRef } from './common.models';

// Enum values as const arrays (for filter options) plus the matching union types.
export const CLAIM_STATUSES = ['New', 'Assigned', 'UnderReview', 'AwaitingInfo', 'Approved', 'Declined', 'Settled', 'Closed'] as const;
export type ClaimStatus = (typeof CLAIM_STATUSES)[number];

export const LOSS_TYPES = ['Motor', 'Property'] as const;
export type LossType = (typeof LOSS_TYPES)[number];

export const PRIORITIES = ['Low', 'Medium', 'High', 'Urgent'] as const;
export type Priority = (typeof PRIORITIES)[number];

export const MARKETS = ['UK', 'IE', 'IN', 'AE', 'SG', 'AU'] as const;
export type Market = (typeof MARKETS)[number];

export type ClaimantType = 'Policyholder' | 'ThirdParty';

/** Sort keys accepted by GET /claims; prefix "-" for descending. */
export const CLAIM_SORT_FIELDS = ['slaDueDate', 'priority', 'reportedAt', 'claimNumber', 'estimatedAmount'] as const;
export type ClaimSortField = (typeof CLAIM_SORT_FIELDS)[number];

export interface ClaimListItem {
  id: string;
  claimNumber: string;
  claimantName: string;
  lossType: LossType;
  market: Market;
  status: ClaimStatus;
  priority: Priority;
  /** null only when status = New. */
  assignedAdjuster: UserRef | null;
  /** UTC, ISO 8601. */
  reportedAt: string;
  /** UTC, ISO 8601. */
  slaDueDate: string;
  isSlaOverdue: boolean;
  daysOpen: number;
  estimatedAmount: Money;
  approvedAmount: Money | null;
  unreadMessageCount: number;
  /** UTC, ISO 8601. */
  lastActivityAt: string;
}

/** Query for GET /claims (contract §5.2). Omitted fields are not sent. */
export interface ClaimListQuery {
  status?: ClaimStatus[];
  market?: Market[];
  lossType?: LossType;
  priority?: Priority[];
  slaOverdue?: boolean;
  /** Supervisor only: an adjuster ID or "unassigned". */
  assignedTo?: string;
  search?: string;
  /** e.g. "slaDueDate" or "-priority". */
  sort?: string;
  page?: number;
  pageSize?: number;
}

/** GET /claims/summary: counts for the caseload chips. */
export interface ClaimSummary {
  open: number;
  slaOverdue: number;
  dueIn48h: number;
  awaitingMe: number;
  awaitingOthers: number;
  unreadMessages: number;
}
