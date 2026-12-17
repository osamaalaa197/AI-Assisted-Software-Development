// Maps every API error to its bilingual message of ui-spec §6 (task-specs shared rule "Errors", T-03 Q5):
// the ProblemDetails code (per field where one code has several messages), then 413, 429, 500 and network errors.
// extract-strings fails the build when a code of api-contract §Errors has no message.
import type ar from '../lib/i18n/ar.json';
import en from '../lib/i18n/en.json';
import { ApiError, NetworkError } from './client';

type Errors = (typeof ar)['errors'];
type Code = keyof Errors;
export type ErrorKey = {
  [C in Code]: Errors[C] extends string ? `errors.${C}` : `errors.${C}.${keyof Errors[C] & string}`;
}[Code];

const messages: Record<string, string | Record<string, string>> = en.errors;
/**
 * Codes of api-contract v1.4 that the SPA shows by their HTTP status, with the message of that status (task-specs
 * T-04 Q1, D-46) — they have no ui-spec §6 row of their own. 401 and 403 lead to the sign-in and 403 pages (T-05);
 * on ANTIFORGERY_INVALID the SPA fetches a fresh token and retries once (T-05) before showing this message.
 * scripts/extract-strings.mjs keeps the same list (BY_STATUS) so the build accepts exactly these codes.
 */
export const BY_STATUS: Record<string, { status: number; key: ErrorKey }> = {
  UNAUTHENTICATED: { status: 401, key: 'errors.http500' },
  FORBIDDEN: { status: 403, key: 'errors.http500' },
  ANTIFORGERY_INVALID: { status: 400, key: 'errors.http500' },
  TOO_MANY_ATTEMPTS: { status: 429, key: 'errors.http429' },
  INTERNAL_ERROR: { status: 500, key: 'errors.http500' },
};

/**
 * API field names whose message is one ui-spec §6 row for several fields (date range; location; name length). A
 * user's full name has the asset name's limit (1–100), so MAX_LENGTH on `fullName` uses the same row (T-07).
 */
const FIELD_ROW: Record<string, string> = {
  from: 'dateRange', to: 'dateRange', lat: 'location', lng: 'location', nameAr: 'name', nameEn: 'name', fullName: 'name',
};

/**
 * Message key for one error; `field` picks that field's own code from `errors` (task-specs T-06 Q1: two fields may
 * fail with different codes) and its per-field message (e.g. MAX_LENGTH on notes).
 */
export function errorKey(error: unknown, field?: string): ErrorKey {
  if (error instanceof NetworkError) return 'errors.network';
  if (!(error instanceof ApiError)) return 'errors.http500';
  const code = (field ? error.problem?.errors?.[field]?.[0] : undefined) ?? error.problem?.code;
  const byStatus = code ? BY_STATUS[code] : undefined;
  if (byStatus) return byStatus.key;
  if (code) {
    const entry = messages[code];
    if (typeof entry === 'string') return `errors.${code}` as ErrorKey;
    if (entry) {
      const row = field ? (FIELD_ROW[field] ?? field) : undefined;
      if (row && row in entry) return `errors.${code}.${row}` as ErrorKey;
      if ('general' in entry) return `errors.${code}.general` as ErrorKey;
    }
  }
  if (error.status === 413) return 'errors.http413';
  if (error.status === 429) return 'errors.http429';
  return 'errors.http500';
}
