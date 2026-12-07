import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ClaimDocument, DocumentCategory } from '../../models/document.models';
import { API_BASE_URL, claimUrl } from './api-config';

/** HTTP calls for a claim's documents (contract §5.4). Uploads need no If-Match. */
@Injectable({ providedIn: 'root' })
export class DocumentsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** Newest first. */
  list(claimId: string): Observable<ClaimDocument[]> {
    return this.http.get<ClaimDocument[]>(`${claimUrl(this.baseUrl, claimId)}/documents`);
  }

  upload(claimId: string, file: File, category: DocumentCategory): Observable<ClaimDocument> {
    const form = new FormData();
    form.append('file', file, file.name);
    form.append('category', category);
    return this.http.post<ClaimDocument>(`${claimUrl(this.baseUrl, claimId)}/documents`, form);
  }

  /** The file as a Blob, fetched with the session cookie (a plain link would show errors as raw JSON). */
  content(claimId: string, documentId: string): Observable<Blob> {
    return this.http.get(`${claimUrl(this.baseUrl, claimId)}/documents/${encodeURIComponent(documentId)}/content`, {
      responseType: 'blob',
    });
  }
}
