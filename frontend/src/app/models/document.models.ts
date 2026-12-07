// Documents from docs/api-contract.md §5.4.
import { UserRef } from './common.models';

export const DOCUMENT_CATEGORIES = ['Photo', 'Estimate', 'Invoice', 'PoliceReport', 'Correspondence', 'Other'] as const;
export type DocumentCategory = (typeof DOCUMENT_CATEGORIES)[number];

export interface ClaimDocument {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  category: DocumentCategory;
  uploadedBy: UserRef;
  /** UTC, ISO 8601. */
  uploadedAt: string;
}

/** Mirrors the backend's upload rules (the server stays authoritative). */
export const UPLOAD_MAX_BYTES = 10 * 1024 * 1024;
export const UPLOAD_ACCEPT = '.pdf,.jpg,.jpeg,.png,application/pdf,image/jpeg,image/png';
export const UPLOAD_ALLOWED_TYPES = ['application/pdf', 'image/jpeg', 'image/png'];
