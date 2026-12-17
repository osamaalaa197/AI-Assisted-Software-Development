// Routes fixed by task-specs T-03 (SCR ids from screen-fr-matrix). Feature pages are reached only through here.
// Every route except sign-in is behind the session guard (T-05).
import type { RouteObject } from 'react-router';
import { AssetDetailsPage } from '../features/assets/pages/AssetDetailsPage';
import { AssetFormPage } from '../features/assets/pages/AssetFormPage';
import { AssetListPage } from '../features/assets/pages/AssetListPage';
import { AssetMapPage } from '../features/assets/pages/AssetMapPage';
import { SignInPage } from '../features/auth/pages/SignInPage';
import { CategoriesPage } from '../features/categories/pages/CategoriesPage';
import { DashboardPage } from '../features/dashboard/pages/DashboardPage';
import { UsersPage } from '../features/users/pages/UsersPage';
import { ForbiddenPage } from './pages/ForbiddenPage';
import { NotFoundPage } from './pages/NotFoundPage';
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
      { path: '/assets/new', element: <AssetFormPage mode="new" /> }, // SCR-06 (SCR-08 inside)
      { path: '/assets/:id/edit', element: <AssetFormPage mode="edit" /> }, // SCR-06 (SCR-08 inside)
      { path: '/assets/:id', element: <AssetDetailsPage /> }, // SCR-05 (SCR-07 is its dialog)
      { path: '/categories', element: <CategoriesPage /> }, // SCR-09
      { path: '/users', element: <UsersPage /> }, // SCR-10 (SCR-11 is its dialog)
      { path: '/403', element: <ForbiddenPage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
];
