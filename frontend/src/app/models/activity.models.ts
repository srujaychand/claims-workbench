// Activities and notes from docs/api-contract.md §5.3.
import { UserRef } from './common.models';

export type ActivityType =
  | 'Created'
  | 'Assigned'
  | 'StatusChanged'
  | 'ClaimUpdated'
  | 'NoteAdded'
  | 'DocumentUploaded'
  | 'MessageSent'
  | 'MessageReceived';

export interface Activity {
  id: string;
  type: ActivityType;
  /** null for system or inbound-repairer events. */
  createdBy: UserRef | null;
  /** UTC, ISO 8601. */
  createdAt: string;
  /** Ready-to-show sentence written by the API. */
  summary: string;
  /** Shape depends on `type` (contract §5.3); the UI reads only `text`, `reason` and `changedFields`. */
  data: ActivityData;
}

export interface ActivityData {
  text?: string;
  reason?: string;
  changedFields?: string[];
  [key: string]: unknown;
}

export interface AddNoteRequest {
  text: string;
}
