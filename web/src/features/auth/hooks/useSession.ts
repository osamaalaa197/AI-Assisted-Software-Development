// Placeholder session until T-05 (task-specs T-03 Q6, D-46): a fixed Admin, the prototype's mock user.
// T-05 replaces this hook with the real session (GET /api/auth/me); every route is open until then.
export type Role = 'ADMIN' | 'VIEWER';
export type Session = { fullName: string; username: string; role: Role };

const placeholder: Session = { fullName: 'خالد العتيبي', username: 'khalid', role: 'ADMIN' };

export function useSession(): Session {
  return placeholder;
}
