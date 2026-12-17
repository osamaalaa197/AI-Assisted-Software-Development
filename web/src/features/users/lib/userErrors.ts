// Where a failed users request is shown (T-07 Q9b): field codes under their field (REQUIRED, MAX_LENGTH,
// INVALID_VALUE, USERNAME_TAKEN; SELF_ROLE_CHANGE and LAST_ACTIVE_ADMIN under Role); anything else as an error toast.
// 401 and 403 are handled for every screen by the app (sign-in / 403 page): no message here.
import { ApiError } from '../../../shared/api/client';
import { errorKey, type ErrorKey } from '../../../shared/api/errors';

export type FieldName = 'fullName' | 'username' | 'role' | 'password';
export type Placed = { fields: Partial<Record<FieldName, ErrorKey>>; toast: ErrorKey | null };

const FIELD_OF_CODE: Record<string, FieldName> = {
  USERNAME_TAKEN: 'username',
  SELF_ROLE_CHANGE: 'role',
  LAST_ACTIVE_ADMIN: 'role',
};
const FIELDS: FieldName[] = ['fullName', 'username', 'role', 'password'];

export function placeError(error: unknown): Placed {
  if (error instanceof ApiError && (error.status === 401 || error.status === 403)) return { fields: {}, toast: null };
  if (error instanceof ApiError) {
    const byCode = error.problem?.code ? FIELD_OF_CODE[error.problem.code] : undefined;
    if (byCode) return { fields: { [byCode]: errorKey(error) }, toast: null };
    const errors = error.problem?.errors ?? {};
    const fields: Placed['fields'] = {};
    for (const field of FIELDS) if (errors[field]) fields[field] = errorKey(error, field);
    if (Object.keys(fields).length > 0) return { fields, toast: null };
  }
  return { fields: {}, toast: errorKey(error) };
}
