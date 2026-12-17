// Users API (api-contract /users, T-07). The only place the users feature calls the HTTP client (ADR-014).
import { apiFetch } from '../../../shared/api/client';
import type { components } from '../../../shared/api/schema';

export type Role = 'ADMIN' | 'VIEWER';
/** DTO `User` (api-contract §Response shapes); `role` narrowed to the two roles of FR-02. */
export type User = Omit<components['schemas']['UserResponse'], 'id' | 'role'> & { id: number; role: Role };
export type UserInput = { fullName: string; username: string; role: Role };

export const USERS_KEY = ['users'] as const;

const json = (method: string, body: unknown): RequestInit => ({
  method,
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify(body),
});

export const listUsers = () => apiFetch<User[]>('/api/users');

export const createUser = (input: UserInput & { password: string }) => apiFetch<User>('/api/users', json('POST', input));

export const updateUser = (id: number, input: UserInput) =>
  apiFetch<User>(`/api/users/${id}` as '/api/users/{id}', json('PUT', input));

export const setActive = (id: number, active: boolean) =>
  apiFetch<void>(
    (active ? `/api/users/${id}/activate` : `/api/users/${id}/deactivate`) as '/api/users/{id}/activate',
    { method: 'POST' },
  );

export const setPassword = (id: number, password: string) =>
  apiFetch<void>(`/api/users/${id}/password` as '/api/users/{id}/password', json('PUT', { password }));
