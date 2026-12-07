// Error body from docs/api-contract.md §1: ProblemDetails (RFC 9457), always with traceId.

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  traceId?: string;
  /** Validation errors (400), keyed by camelCase field name. */
  errors?: Record<string, string[]>;
  /** 409 only. */
  currentVersion?: number;
  /** 422 invalid transition only. */
  allowedTransitions?: string[];
}
