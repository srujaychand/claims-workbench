import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  ClaimDetail,
  ClaimListItem,
  ClaimListQuery,
  ClaimSummary,
  TransitionRequest,
  UpdateClaimRequest,
} from '../../models/claim.models';
import { PagedResult } from '../../models/common.models';
import { API_BASE_URL, claimUrl } from './api-config';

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

  get(id: string): Observable<ClaimDetail> {
    return this.http.get<ClaimDetail>(this.claimUrl(id));
  }

  // Writes to the claim row send If-Match with the version the user was looking at (contract §1).
  // The response body carries the new version, so the ETag header isn't read separately.

  update(id: string, version: number, request: UpdateClaimRequest): Observable<ClaimDetail> {
    return this.http.put<ClaimDetail>(this.claimUrl(id), request, { headers: ifMatch(version) });
  }

  transition(id: string, version: number, request: TransitionRequest): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.claimUrl(id)}/transitions`, request, { headers: ifMatch(version) });
  }

  /** Supervisor only. */
  assign(id: string, version: number, adjusterId: string): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.claimUrl(id)}/assign`, { adjusterId }, { headers: ifMatch(version) });
  }

  private claimUrl(id: string): string {
    return claimUrl(this.baseUrl, id);
  }
}

function ifMatch(version: number): Record<string, string> {
  return { 'If-Match': `"${version}"` };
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
