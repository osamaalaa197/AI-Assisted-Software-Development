// Sign-in API (api-contract /auth/*, T-04). The only place the auth feature calls the HTTP client (ADR-014).
import { apiFetch } from '../../../shared/api/client';
import type { components } from '../../../shared/api/schema';

export type Role = 'ADMIN' | 'VIEWER';
/** GET /auth/me (DTO `Me`); `role` narrowed to the two roles of FR-02. */
export type Me = Omit<components['schemas']['MeResponse'], 'id' | 'role'> & { id: number; role: Role };

/** Query key of the session; `null` in the cache = signed out on purpose (no return URL kept). */
export const ME_KEY = ['auth', 'me'] as const;

export const fetchMe = () => apiFetch<Me>('/api/auth/me');

export const login = (username: string, password: string) =>
  apiFetch<void>('/api/auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, password }),
  });

export const logout = () => apiFetch<void>('/api/auth/logout', { method: 'POST' });
