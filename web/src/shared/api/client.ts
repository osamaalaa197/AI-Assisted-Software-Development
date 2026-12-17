// The one HTTP client (ADR-014): only features/*/api call it. Session cookie (same origin), antiforgery header on
// every state-changing call (api-contract: X-XSRF-TOKEN from the XSRF-TOKEN cookie), RFC 9457 errors → ApiError,
// no answer at all → NetworkError. Paths are typed from the generated OpenAPI types: a removed endpoint fails tsc.
import type { paths } from './schema';

export type ApiPath = keyof paths;

/** RFC 9457 Problem Details with the stable code of api-contract §Errors. */
export type ProblemDetails = {
  type?: string;
  title?: string;
  status?: number;
  code?: string;
  errors?: Record<string, string[]>;
  /** CATEGORY_IN_USE: assets (active and archived) that use the category (task-specs T-06 Q2). */
  count?: number;
};

export class ApiError extends Error {
  constructor(readonly status: number, readonly problem: ProblemDetails | null) {
    super(`HTTP ${status}${problem?.code ? ` ${problem.code}` : ''}`);
    this.name = 'ApiError';
  }
}

export class NetworkError extends Error {
  constructor(cause: unknown) {
    super('Network error', { cause });
    this.name = 'NetworkError';
  }
}

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS']);

function cookie(name: string): string | undefined {
  const entry = document.cookie.split('; ').find((c) => c.startsWith(`${name}=`));
  return entry ? decodeURIComponent(entry.slice(name.length + 1)) : undefined;
}

async function send(path: string, init: RequestInit, method: string, write: boolean): Promise<Response> {
  const headers = new Headers(init.headers);
  headers.set('Accept', 'application/json');
  if (write) {
    const token = cookie('XSRF-TOKEN');
    if (token) headers.set('X-XSRF-TOKEN', token);
  }
  try {
    return await fetch(path, { ...init, method, headers, credentials: 'same-origin' });
  } catch (error) {
    throw new NetworkError(error);
  }
}

/** A fresh `XSRF-TOKEN` cookie for the current user (api-contract GET /auth/antiforgery). */
async function fetchXsrfToken() {
  const response = await send('/api/auth/antiforgery', {}, 'GET', false);
  if (!response.ok) throw new ApiError(response.status, null);
}

async function isAntiforgeryRejection(response: Response) {
  if (response.status !== 400) return false;
  try {
    return ((await response.clone().json()) as ProblemDetails).code === 'ANTIFORGERY_INVALID';
  } catch {
    return false;
  }
}

/**
 * Calls the API; `path` may carry a query string after a typed path. Writes carry the antiforgery token: fetched
 * first when there is none yet; on ANTIFORGERY_INVALID a fresh token is fetched and the request retried once
 * (task-specs T-04 Q1, D-46) — a second rejection is thrown like any error (its message is the 500 message).
 */
export async function apiFetch<T = unknown>(path: ApiPath | `${ApiPath}?${string}`, init: RequestInit = {}): Promise<T> {
  const method = (init.method ?? 'GET').toUpperCase();
  const write = !SAFE_METHODS.has(method);
  if (write && !cookie('XSRF-TOKEN')) await fetchXsrfToken();
  let response = await send(path, init, method, write);
  if (write && (await isAntiforgeryRejection(response))) {
    await fetchXsrfToken();
    response = await send(path, init, method, write);
  }
  if (!response.ok) {
    let problem: ProblemDetails | null = null;
    try {
      problem = (await response.json()) as ProblemDetails;
    } catch {
      problem = null;
    }
    throw new ApiError(response.status, problem);
  }
  if (response.status === 204 || response.headers.get('Content-Length') === '0') return undefined as T;
  const type = response.headers.get('Content-Type') ?? '';
  return (type.includes('json') ? await response.json() : undefined) as T;
}
