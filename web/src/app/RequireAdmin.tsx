// Admin-only screens (FR-02): a Viewer who opens one directly sees the 403 page in place, inside the shell, as the
// prototype does (T-05 Q3). Only the screen is hidden: the server enforces the role on every endpoint (TC-076).
import type { ReactNode } from 'react';
import { useSession } from '../features/auth/hooks/useSession';
import { ForbiddenPage } from './pages/ForbiddenPage';

export function RequireAdmin({ children }: { children: ReactNode }) {
  return useSession()?.role === 'ADMIN' ? children : <ForbiddenPage />;
}
