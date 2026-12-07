import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { AuthService } from '../../../core/auth/auth.service';
import { ClaimDetail, ClaimStatus } from '../../../models/claim.models';
import { PriorityTag } from '../../../shared/components/priority-tag/priority-tag';
import { StatusTag } from '../../../shared/components/status-tag/status-tag';
import { Tag } from '../../../shared/components/tag/tag';
import { EnumLabelPipe } from '../../../shared/pipes/enum-label.pipe';
import { AssignDialog } from '../assign-dialog/assign-dialog';
import { ClaimDetailStore } from '../claim-detail-store';
import { TransitionDialog, TransitionDialogData } from '../transition-dialog/transition-dialog';

/**
 * Claim number, tags, key facts and the actions. The status menu lists exactly the API's
 * `allowedTransitions`; the UI never decides what is allowed (CLAUDE.md §9).
 */
@Component({
  selector: 'pv-claim-header',
  imports: [DatePipe, MatButtonModule, MatIconModule, MatMenuModule, StatusTag, PriorityTag, Tag, EnumLabelPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './claim-header.html',
  styleUrl: './claim-header.scss',
})
export class ClaimHeader {
  readonly claim = input.required<ClaimDetail>();
  protected readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly store = inject(ClaimDetailStore);

  protected openTransition(toStatus: ClaimStatus): void {
    this.dialog.open<TransitionDialog, TransitionDialogData>(TransitionDialog, {
      data: { toStatus, store: this.store },
      width: '480px',
      autoFocus: 'first-tabbable',
    });
  }

  protected openAssign(): void {
    this.dialog.open(AssignDialog, { data: { store: this.store }, width: '480px' });
  }
}
