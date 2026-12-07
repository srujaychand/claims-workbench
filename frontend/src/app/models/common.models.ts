// Shared shapes from docs/api-contract.md §4. Must match the contract exactly.

/** Money: decimal amount plus ISO 4217 currency code. */
export interface Money {
  amount: number;
  currency: string;
}

export interface UserRef {
  id: string;
  name: string;
}

export interface RepairerRef {
  id: string;
  name: string;
}

/** Paged list: `page` starts at 1. */
export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export type Role = 'Adjuster' | 'Supervisor';
