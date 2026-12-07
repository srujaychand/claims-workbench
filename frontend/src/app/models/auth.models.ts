// Auth shapes from docs/api-contract.md §5.1.
import { Role } from './common.models';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface User {
  id: string;
  name: string;
  email: string;
  role: Role;
}

/** The token itself is never in the body: it is set as an HttpOnly cookie that scripts cannot read. */
export interface LoginResponse {
  /** UTC, ISO 8601. */
  expiresAt: string;
  user: User;
}
