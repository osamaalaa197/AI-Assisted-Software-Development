// Routes fixed by task-specs T-03 (SCR ids from screen-fr-matrix). Feature pages are reached only through here.
// Every route except sign-in is behind the session guard; admin-only screens show the 403 page to a Viewer (T-05).
import { useQueryClient } from '@tanstack/react-query';
import type { RouteObject } from 'react-router';
import { AssetDetailsPage } from '../features/assets/pages/AssetDetailsPage';
import { AssetFormPage } from '../features/assets/pages/AssetFormPage';
import { AssetListPage } from '../features/assets/pages/AssetListPage';
import { AssetMapPage } from '../features/assets/pages/AssetMapPage';
import { ME_KEY } from '../features/auth/api/auth';
import { useMe } from '../features/auth/hooks/useMe';
import { SignInPage } from '../features/auth/pages/SignInPage';
import { CategoriesPage } from '../features/categories/pages/CategoriesPage';
import { DashboardPage } from '../features/dashboard/pages/DashboardPage';
import { UsersPage } from '../features/users/pages/UsersPage';
import { ForbiddenPage } from './pages/ForbiddenPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { RequireAdmin } from './RequireAdmin';
import { RequireSession } from './RequireSession';
import { Shell } from './Shell';

export const routes: RouteObject[] = [
  { path: '/login', element: <SignInPage /> }, // SCR-01
  {
    element: (
      <RequireSession>
        <Shell />
      </RequireSession>
    ),
    children: [
      { path: '/', element: <DashboardPage /> }, // SCR-02
      { path: '/map', element: <AssetMapPage /> }, // SCR-03
      { path: '/assets', element: <AssetListPage /> }, // SCR-04
      { path: '/assets/new', element: <RequireAdmin><AssetFormPage mode="new" /></RequireAdmin> }, // SCR-06 (SCR-08 inside)
      { path: '/assets/:id/edit', element: <RequireAdmin><AssetFormPage mode="edit" /></RequireAdmin> }, // SCR-06 (SCR-08 inside)
      { path: '/assets/:id', element: <AssetDetailsPage /> }, // SCR-05 (SCR-07 is its dialog)
      { path: '/categories', element: <RequireAdmin><CategoriesPage /></RequireAdmin> }, // SCR-09
      { path: '/users', element: <RequireAdmin><UsersRoute /></RequireAdmin> }, // SCR-10 (SCR-11 is its dialog)
      { path: '/403', element: <ForbiddenPage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
];

/**
 * SCR-10 needs the signed-in admin's id for the own-row rules (FR-07); features do not import each other (ADR-014),
 * so the app passes it in, and refreshes the session after the admin changed their own row (T-07).
 */
function UsersRoute() {
  const me = useMe();
  const queryClient = useQueryClient();
  return (
    <UsersPage selfId={me.data?.id ?? null} onSelfChanged={() => void queryClient.invalidateQueries({ queryKey: ME_KEY })} />
  );
}
