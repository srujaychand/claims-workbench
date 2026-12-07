import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { ApiError } from '../../../core/api/api-error';
import { DocumentsApi } from '../../../core/api/documents-api';
import {
  ClaimDocument,
  DOCUMENT_CATEGORIES,
  DocumentCategory,
  UPLOAD_ACCEPT,
  UPLOAD_ALLOWED_TYPES,
  UPLOAD_MAX_BYTES,
} from '../../../models/document.models';
import { ErrorBanner } from '../../../shared/components/error-banner/error-banner';
import { EnumLabelPipe } from '../../../shared/pipes/enum-label.pipe';
import { FileSizePipe } from '../../../shared/pipes/file-size.pipe';
import { ClaimDetailStore } from '../claim-detail-store';

/** Documents on the claim: list, download and upload (PDF, JPEG, PNG; max 10 MB, checked again by the API). */
@Component({
  selector: 'pv-claim-documents',
  imports: [DatePipe, ReactiveFormsModule, MatFormFieldModule, MatSelectModule, MatButtonModule, MatIconModule, ErrorBanner, EnumLabelPipe, FileSizePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './claim-documents.html',
  styleUrl: './claim-documents.scss',
})
export class ClaimDocuments {
  readonly claimId = input.required<string>();
  private readonly api = inject(DocumentsApi);
  private readonly store = inject(ClaimDetailStore);

  protected readonly accept = UPLOAD_ACCEPT;
  protected readonly categories = DOCUMENT_CATEGORIES;
  protected readonly documents = rxResource({
    params: () => ({ id: this.claimId(), changes: this.store.changes() }),
    stream: ({ params }) => this.api.list(params.id),
  });
  protected readonly loadError = computed(() => (this.documents.error() as ApiError | undefined) ?? null);

  protected readonly file = signal<File | null>(null);
  protected readonly fileProblem = signal<string | null>(null);
  // A FormGroup bound with [formGroup], so (ngSubmit) is Angular's (a bare <form> would do a native submit).
  protected readonly form = new FormGroup({
    category: new FormControl<DocumentCategory | null>(null, Validators.required),
  });
  protected readonly category = this.form.controls.category;
  protected readonly uploading = signal(false);
  protected readonly downloadingId = signal<string | null>(null);
  protected readonly error = signal<ApiError | null>(null);

  protected onFileChosen(input: HTMLInputElement): void {
    const file = input.files?.[0] ?? null;
    input.value = ''; // choosing the same file again still fires change
    this.error.set(null);
    this.file.set(file);
    this.fileProblem.set(file ? checkFile(file) : null);
  }

  protected upload(formDir: FormGroupDirective): void {
    const file = this.file();
    if (!file || this.fileProblem() || this.category.invalid || this.uploading()) {
      this.category.markAsTouched();
      return;
    }
    this.uploading.set(true);
    this.error.set(null);
    this.api.upload(this.claimId(), file, this.category.value!).subscribe({
      next: () => {
        this.uploading.set(false);
        this.file.set(null);
        formDir.resetForm();
        this.store.childAdded();
      },
      error: (e: unknown) => {
        this.uploading.set(false);
        this.error.set(e instanceof ApiError ? e : null);
      },
    });
  }

  /** Fetches the file with the session cookie, then saves it under its original name. */
  protected download(doc: ClaimDocument): void {
    this.downloadingId.set(doc.id);
    this.error.set(null);
    this.api.content(this.claimId(), doc.id).subscribe({
      next: (blob) => {
        this.downloadingId.set(null);
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = doc.fileName;
        link.click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
      },
      error: (e: unknown) => {
        this.downloadingId.set(null);
        this.error.set(e instanceof ApiError ? e : null);
      },
    });
  }

  protected icon(contentType: string): string {
    return contentType === 'application/pdf' ? 'picture_as_pdf' : 'image';
  }
}

/** Same limits as the API (contract §5.4); a quick check before uploading. Returns a problem or null. */
function checkFile(file: File): string | null {
  if (file.size === 0) return 'The file is empty.';
  if (file.size > UPLOAD_MAX_BYTES) return 'The file is larger than 10 MB.';
  if (!UPLOAD_ALLOWED_TYPES.includes(file.type) || !/\.(pdf|jpe?g|png)$/i.test(file.name)) {
    return 'Only PDF, JPEG and PNG files can be uploaded.';
  }
  return null;
}
