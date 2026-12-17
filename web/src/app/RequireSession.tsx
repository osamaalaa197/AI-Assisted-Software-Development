// Session guard (task-specs T-05): every screen except sign-in needs GET /auth/me to succeed. No session (401) →
// sign-in with this page as a same-origin return URL; signed out in this tab (`null`) → sign-in without one. Any other
// failure → the error state with Retry (ui-spec §5, NFR-12). Nothing is shown while the check runs.
import type { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router';
import { isSignedOut, useMe } from '../features/auth/hooks/useMe';
import { signInPath } from '../features/auth/lib/returnUrl';
import { ErrorState } from '../shared/ui/ErrorState';

export function RequireSession({ children }: { children: ReactNode }) {
  const me = useMe();
  const location = useLocation();
  if (isSignedOut(me)) {
    const to = me.data === null ? '/login' : signInPath(location.pathname + location.search + location.hash);
    return <Navigate to={to} replace />;
  }
  if (me.data) return children;
  if (me.isError) {
    return (
      <main>
        <ErrorState error={me.error} onRetry={() => void me.refetch()} />
      </main>
    );
  }
  return null;
}
