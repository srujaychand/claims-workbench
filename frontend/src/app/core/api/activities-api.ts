import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Activity } from '../../models/activity.models';
import { API_BASE_URL, claimUrl } from './api-config';

/** HTTP calls for a claim's activities and notes (contract §5.3). Notes need no If-Match. */
@Injectable({ providedIn: 'root' })
export class ActivitiesApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** Newest first. */
  list(claimId: string): Observable<Activity[]> {
    return this.http.get<Activity[]>(`${claimUrl(this.baseUrl, claimId)}/activities`);
  }

  addNote(claimId: string, text: string): Observable<Activity> {
    return this.http.post<Activity>(`${claimUrl(this.baseUrl, claimId)}/notes`, { text });
  }
}
