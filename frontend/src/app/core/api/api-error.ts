import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from '../../models/problem-details';

/**
 * An API failure in a shape the UI can show: a user-friendly message, the field errors and the trace ID
 * (shown as "Reference: …" so users can report it, CLAUDE.md §8a). Every HTTP error reaching a component
 * is one of these (see errorInterceptor).
 */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly traceId: string | null,
    readonly fieldErrors: Record<string, string[]>,
    readonly problem: ProblemDetails | null,
  ) {
    super(message);
    this.name = 'ApiError';
  }

  static from(response: HttpErrorResponse): ApiError {
    const problem = isProblemDetails(response.error) ? response.error : null;
    const traceId = problem?.traceId ?? response.headers?.get('X-Trace-Id') ?? null;
    return new ApiError(response.status, friendlyMessage(response.status, problem), traceId, problem?.errors ?? {}, problem);
  }
}

/** The server's own wording where it is meant for users (detail), otherwise a plain message per status. */
function friendlyMessage(status: number, problem: ProblemDetails | null): string {
  switch (status) {
    case 0:
      return "Can't reach the server. Check your connection and try again.";
    case 400:
      // The first field message is more useful than a generic line, e.g. for an upload with no matching field.
      return problem?.detail ?? firstFieldError(problem) ?? 'Some fields need attention.';
    case 401:
      // Login failures carry their message in the title ("Invalid email or password.").
      return problem?.detail ?? problem?.title ?? 'Your session has ended. Please sign in again.';
    case 403:
      return problem?.detail ?? "You don't have permission to do that.";
    case 404:
      return problem?.detail ?? "That item doesn't exist.";
    case 409:
      return 'This claim was updated by someone else.';
    case 422:
      return problem?.detail ?? "That action isn't allowed right now.";
    default:
      return status >= 500 ? 'Something went wrong on our side. Please try again.' : (problem?.detail ?? problem?.title ?? 'Request failed.');
  }
}

function firstFieldError(problem: ProblemDetails | null): string | undefined {
  return Object.values(problem?.errors ?? {}).find((messages) => messages.length > 0)?.[0];
}

function isProblemDetails(body: unknown): body is ProblemDetails {
  return typeof body === 'object' && body !== null && ('title' in body || 'status' in body || 'traceId' in body);
}
