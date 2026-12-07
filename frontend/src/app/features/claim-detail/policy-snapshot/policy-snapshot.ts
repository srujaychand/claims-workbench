import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { ClaimDetail } from '../../../models/claim.models';
import { Money } from '../../../models/common.models';
import { SectionCard } from '../../../shared/components/section-card/section-card';
import { MoneyPipe } from '../../../shared/pipes/money.pipe';

/** Policy snapshot and the claim's amounts. Net payable is a display calculation only (contract §4). */
@Component({
  selector: 'pv-policy-snapshot',
  imports: [DatePipe, MatIconModule, SectionCard, MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './policy-snapshot.html',
  styleUrl: './policy-snapshot.scss',
})
export class PolicySnapshotCard {
  readonly claim = input.required<ClaimDetail>();

  /** approved − excess, not below zero. Only shown once the claim has an approved amount. */
  protected readonly netPayable = computed<Money | null>(() => {
    const { approvedAmount, policy } = this.claim();
    if (!approvedAmount) return null;
    const net = Math.max(0, Math.round((approvedAmount.amount - policy.excess.amount) * 100) / 100);
    return { amount: net, currency: approvedAmount.currency };
  });
}
