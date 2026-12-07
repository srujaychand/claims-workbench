import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ClaimListItem, ClaimListQuery, ClaimSummary } from '../../models/claim.models';
import { PagedResult } from '../../models/common.models';
import { API_BASE_URL } from './api-config';

/** HTTP calls for /claims (contract §5.2). */
@Injectable({ providedIn: 'root' })
export class ClaimsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  list(query: ClaimListQuery): Observable<PagedResult<ClaimListItem>> {
    return this.http.get<PagedResult<ClaimListItem>>(`${this.baseUrl}/claims`, { params: toParams(query) });
  }

  summary(assignedTo?: string): Observable<ClaimSummary> {
    return this.http.get<ClaimSummary>(`${this.baseUrl}/claims/summary`, { params: toParams({ assignedTo }) });
  }
}

/** Arrays become repeated keys (?status=A&status=B); empty values are left out. */
function toParams(query: object): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(query)) {
    if (value === undefined || value === null || value === '') continue;
    if (Array.isArray(value)) {
      for (const item of value) params = params.append(key, String(item));
    } else {
      params = params.set(key, String(value));
    }
  }
  return params;
}
