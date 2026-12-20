// Dashboard API (api-contract `GET /dashboard`, T-14). The only place the dashboard feature calls the HTTP client.
import { apiFetch } from '../../../shared/api/client';
import type { components } from '../../../shared/api/schema';

/**
 * DTO `DashboardResponse`: active-asset counts — total, per status (all three keys), per category (every category).
 * Numbers narrowed to `number` (the generator types integers as string | number, as in the categories feature).
 */
export type CategoryCount = { id: number; nameAr: string; nameEn: string; count: number };
export type Dashboard = { total: number; byStatus: Record<string, number>; byCategory: CategoryCount[] };
export type DashboardWire = components['schemas']['DashboardResponse'];

export const DASHBOARD_KEY = ['dashboard'] as const;

export const fetchDashboard = () => apiFetch<Dashboard>('/api/dashboard');

/**
 * The signed-in role, for the admin-only "Add asset" action. Same key and request as the session (features/auth,
 * ME_KEY), so the cache is shared; read here because lint forbids importing another feature.
 */
export const ROLE_KEY = ['auth', 'me'] as const;

export const fetchRole = () => apiFetch<{ role: 'ADMIN' | 'VIEWER' }>('/api/auth/me');
