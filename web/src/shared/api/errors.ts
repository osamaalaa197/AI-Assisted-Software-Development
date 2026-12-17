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
/** API field names whose message is one ui-spec §6 row for both (date range; location). */
const FIELD_ROW: Record<string, string> = { from: 'dateRange', to: 'dateRange', lat: 'location', lng: 'location' };

/** Message key for one error; `field` picks a per-field message (e.g. MAX_LENGTH on notes). */
export function errorKey(error: unknown, field?: string): ErrorKey {
  if (error instanceof NetworkError) return 'errors.network';
  if (!(error instanceof ApiError)) return 'errors.http500';
  const code = error.problem?.code ?? (field ? error.problem?.errors?.[field]?.[0] : undefined);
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
