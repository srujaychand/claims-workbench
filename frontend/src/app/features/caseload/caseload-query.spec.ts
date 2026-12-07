import { convertToParamMap } from '@angular/router';
import { enumLabel } from '../../shared/pipes/enum-label.pipe';
import { hasFilters, parseCaseloadQuery } from './caseload-query';

describe('parseCaseloadQuery', () => {
  it('uses the contract defaults for an empty URL', () => {
    const q = parseCaseloadQuery(convertToParamMap({}), false);
    expect(q).toMatchObject({ sort: 'slaDueDate', page: 1, pageSize: 20 });
    expect(hasFilters(q)).toBe(false);
  });

  it('reads repeated and single values', () => {
    const q = parseCaseloadQuery(
      convertToParamMap({ status: ['UnderReview', 'AwaitingInfo'], market: 'UK', lossType: 'Motor', slaOverdue: 'true', sort: '-priority', page: '3', pageSize: '50' }),
      false,
    );
    expect(q).toMatchObject({
      status: ['UnderReview', 'AwaitingInfo'],
      market: ['UK'],
      lossType: 'Motor',
      slaOverdue: true,
      sort: '-priority',
      page: 3,
      pageSize: 50,
    });
    expect(hasFilters(q)).toBe(true);
  });

  it('drops values the API would reject', () => {
    const q = parseCaseloadQuery(
      convertToParamMap({ status: ['Bogus'], market: 'XX', lossType: 'Boat', sort: 'claimantName', page: '0', pageSize: '1000', search: '   ' }),
      false,
    );
    expect(q).toMatchObject({ status: undefined, market: undefined, lossType: undefined, sort: 'slaDueDate', page: 1, pageSize: 20, search: undefined });
  });

  it('reads assignedTo for supervisors only', () => {
    const params = convertToParamMap({ assignedTo: 'unassigned' });
    expect(parseCaseloadQuery(params, true).assignedTo).toBe('unassigned');
    expect(parseCaseloadQuery(params, false).assignedTo).toBeUndefined();
  });
});

describe('enumLabel', () => {
  it.each([
    ['UnderReview', 'Under review'],
    ['AwaitingInfo', 'Awaiting info'],
    ['ThirdParty', 'Third party'],
    ['Motor', 'Motor'],
    ['UK', 'UK'],
  ])('%s → %s', (value, label) => expect(enumLabel(value)).toBe(label));
});
