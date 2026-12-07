// Reference data from docs/api-contract.md §5.6.
import { Market } from './claim.models';

/** GET /adjusters (Supervisor only). */
export interface Adjuster {
  id: string;
  name: string;
  email: string;
  markets: Market[];
  openClaimCount: number;
}

/** GET /repairers. */
export interface Repairer {
  id: string;
  name: string;
  market: Market;
  email: string;
  phone: string;
}
