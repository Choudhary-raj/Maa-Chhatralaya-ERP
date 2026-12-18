import type { ApiErrorBody } from './types';

/** Error thrown for every non-2xx response and for transport failures (status 0). */
export class ApiError extends Error {
  readonly status: number;
  readonly errorCode?: string;
  readonly traceId?: string;
  readonly retryAfterSeconds?: number;

  constructor(
    status: number,
    message: string,
    options: { errorCode?: string | null; traceId?: string | null; retryAfterSeconds?: number } = {}
  ) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.errorCode = options.errorCode ?? undefined;
    this.traceId = options.traceId ?? undefined;
    this.retryAfterSeconds = options.retryAfterSeconds;
  }

  /** 401: the credentials/session are not valid. */
  get isUnauthenticated(): boolean {
    return this.status === 401;
  }
  /** 403: signed in, but the backend refused this action. Never a reason to sign out. */
  get isForbidden(): boolean {
    return this.status === 403;
  }
  /** 400: the backend rejected the request shape/validation. */
  get isBadRequest(): boolean {
    return this.status === 400;
  }
  /** 409: backend business-rule conflict (BUSINESS_RULE). */
  get isConflict(): boolean {
    return this.status === 409;
  }
}

export function messageForStatus(status: number): string {
  switch (status) {
    case 0:
      return 'Cannot reach the server. Check your connection and try again.';
    case 400:
      return 'The request was not valid. Please check your selection and try again.';
    case 401:
      return 'Your session is not valid. Please sign in again.';
    case 403:
      return 'You do not have permission to do this.';
    case 404:
      return 'The requested record was not found.';
    case 409:
      return 'This conflicts with the current data.';
    case 429:
      return 'Too many requests. Please wait a moment and try again.';
    default:
      return status >= 500 ? 'The server had a problem. Please try again.' : 'The request failed.';
  }
}

/** First few model-validation messages from an ASP.NET ValidationProblemDetails body. */
function validationMessage(body: ApiErrorBody | null): string | undefined {
  const lines = Object.values(body?.errors ?? {})
    .flat()
    .filter((line) => typeof line === 'string' && line.trim());
  return lines.length ? lines.slice(0, 3).join(' ') : undefined;
}

export function toApiError(status: number, body: ApiErrorBody | null, retryAfter?: number): ApiError {
  const message =
    body?.message?.trim() ||
    validationMessage(body) ||
    (status === 400 ? body?.detail?.trim() : undefined) ||
    messageForStatus(status);
  return new ApiError(status, message, {
    errorCode: body?.errorCode,
    traceId: body?.traceId,
    retryAfterSeconds: retryAfter,
  });
}
