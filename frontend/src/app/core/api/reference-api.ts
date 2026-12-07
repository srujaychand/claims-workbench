import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Market } from '../../models/claim.models';
import { Adjuster, Repairer } from '../../models/reference.models';
import { API_BASE_URL } from './api-config';

/** HTTP calls for reference data (contract §5.6). */
@Injectable({ providedIn: 'root' })
export class ReferenceApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** Supervisor only (403 for adjusters). */
  adjusters(): Observable<Adjuster[]> {
    return this.http.get<Adjuster[]>(`${this.baseUrl}/adjusters`);
  }

  repairers(market?: Market): Observable<Repairer[]> {
    return this.http.get<Repairer[]>(`${this.baseUrl}/repairers`, { params: market ? { market } : {} });
  }
}
