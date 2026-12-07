import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { RepairerMessage } from '../../models/message.models';
import { API_BASE_URL, claimUrl } from './api-config';

/** HTTP calls for a claim's repairer messages (contract §5.5). Sending is synchronous. */
@Injectable({ providedIn: 'root' })
export class MessagesApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** Oldest first. */
  list(claimId: string): Observable<RepairerMessage[]> {
    return this.http.get<RepairerMessage[]>(`${claimUrl(this.baseUrl, claimId)}/messages`);
  }

  send(claimId: string, repairerId: string, body: string): Observable<RepairerMessage> {
    return this.http.post<RepairerMessage>(`${claimUrl(this.baseUrl, claimId)}/messages`, { repairerId, body });
  }

  /** Marks every unread inbound message on the claim as read. Doesn't change the claim's version. */
  markRead(claimId: string): Observable<void> {
    return this.http.post<void>(`${claimUrl(this.baseUrl, claimId)}/messages/mark-read`, null);
  }
}
