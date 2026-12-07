// Repairer messages from docs/api-contract.md §5.5.
import { RepairerRef, UserRef } from './common.models';

export type MessageDirection = 'Outbound' | 'Inbound';

export interface RepairerMessage {
  id: string;
  repairer: RepairerRef;
  direction: MessageDirection;
  body: string;
  /** null for Inbound. */
  sentBy: UserRef | null;
  /** UTC, ISO 8601. */
  sentAt: string;
  status: string;
  /** Only meaningful for Inbound; null = unread. */
  readAt: string | null;
}

export interface SendMessageRequest {
  repairerId: string;
  body: string;
}
