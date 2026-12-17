// The signed-in user (GET /auth/me) for screens inside the session guard (app/RequireSession) — T-05 replaced the
// T-03 placeholder (task-specs T-03 Q6). `null` only for the moment between sign-out and the guard's redirect.
// The server still enforces every role rule (FR-02).
import type { Me, Role } from '../api/auth';
import { isSignedOut, useMe } from './useMe';

export type { Role };
export type Session = Pick<Me, 'fullName' | 'username' | 'role'>;

export function useSession(): Session | null {
  const me = useMe();
  return me.data && !isSignedOut(me) ? me.data : null;
}
