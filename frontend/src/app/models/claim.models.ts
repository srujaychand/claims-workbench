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

export const CLAIMANT_TYPES = ['Policyholder', 'ThirdParty'] as const;
export type ClaimantType = (typeof CLAIMANT_TYPES)[number];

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

/** Policy snapshot inside ClaimDetail. Dates are YYYY-MM-DD. */
export interface PolicySnapshot {
  id: string;
  policyNumber: string;
  holderName: string;
  product: string;
  inceptionDate: string;
  expiryDate: string;
  excess: Money;
  coverageLimit: Money;
  isLossDateCovered: boolean;
}

/** GET /claims/{id}. `version` is the same value as the ETag. */
export interface ClaimDetail extends ClaimListItem {
  /** YYYY-MM-DD. */
  lossDate: string;
  lossLocation: string;
  lossDescription: string;
  claimantType: ClaimantType;
  claimantEmail: string | null;
  claimantPhone: string | null;
  vehicleRegistration: string | null;
  propertyAddress: string | null;
  closedAt: string | null;
  policy: PolicySnapshot;
  /** Already filtered for the current user. The UI shows exactly these. */
  allowedTransitions: ClaimStatus[];
  version: number;
}

/** PUT /claims/{id}: all editable fields (full replacement of the editable set). */
export interface UpdateClaimRequest {
  lossDate: string;
  lossLocation: string;
  lossDescription: string;
  priority: Priority;
  estimatedAmount: number;
  claimantName: string;
  claimantType: ClaimantType;
  claimantEmail: string | null;
  claimantPhone: string | null;
  vehicleRegistration: string | null;
  propertyAddress: string | null;
}

/** POST /claims/{id}/transitions. */
export interface TransitionRequest {
  toStatus: ClaimStatus;
  approvedAmount?: number;
  reason?: string;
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
