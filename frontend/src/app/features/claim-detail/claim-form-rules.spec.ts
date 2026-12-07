import { FormControl } from '@angular/forms';
import { fileSize } from '../../shared/pipes/file-size.pipe';
import { approvedAmountRequiredFor, emptyToNull, maxTwoDecimals, notBlank, notInFuture, reasonRequiredFor, todayIso } from './claim-form-rules';

describe('claim form rules (mirrors of contract §5.2)', () => {
  it('requires a reason only for AwaitingInfo and Declined', () => {
    expect(reasonRequiredFor('AwaitingInfo')).toBe(true);
    expect(reasonRequiredFor('Declined')).toBe(true);
    expect(reasonRequiredFor('Approved')).toBe(false);
    expect(reasonRequiredFor('UnderReview')).toBe(false);
  });

  it('requires an approved amount only for Approved', () => {
    expect(approvedAmountRequiredFor('Approved')).toBe(true);
    expect(approvedAmountRequiredFor('Settled')).toBe(false);
  });

  it.each([
    [100, null],
    [100.5, null],
    [100.25, null],
    [100.255, { decimals: true }],
    [null, null],
  ])('maxTwoDecimals(%s)', (value, expected) => {
    expect(maxTwoDecimals(new FormControl(value))).toEqual(expected);
  });

  it('rejects dates after today', () => {
    expect(notInFuture(new FormControl(todayIso()))).toBeNull();
    expect(notInFuture(new FormControl('2999-01-01'))).toEqual({ future: true });
  });

  it('treats whitespace as blank and empty optional text as null', () => {
    expect(notBlank(new FormControl('   '))).toEqual({ required: true });
    expect(notBlank(new FormControl(' x '))).toBeNull();
    expect(emptyToNull('  ')).toBeNull();
    expect(emptyToNull(' AB12 CDE ')).toBe('AB12 CDE');
  });
});

describe('fileSize', () => {
  it.each([
    [70, '70 B'],
    [482113, '471 KB'],
    [3.4 * 1024 * 1024, '3.4 MB'],
  ])('%s → %s', (bytes, label) => expect(fileSize(bytes)).toBe(label));
});
