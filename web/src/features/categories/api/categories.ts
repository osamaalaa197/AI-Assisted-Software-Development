// Categories API (api-contract /categories, T-06). The only place the categories feature calls the HTTP client.
import { apiFetch } from '../../../shared/api/client';
import type { components } from '../../../shared/api/schema';

/** DTO `Category`; ids and counts narrowed to numbers (the generator allows numeric strings). */
export type Category = Omit<components['schemas']['CategoryResponse'], 'id' | 'assetCount'> & { id: number; assetCount: number };
export type CategoryNames = { nameAr: string; nameEn: string };

export const CATEGORIES_KEY = ['categories'] as const;

export const fetchCategories = () => apiFetch<Category[]>('/api/categories');

const send = (method: 'POST' | 'PUT', names: CategoryNames, id?: number) =>
  apiFetch<Category>(id === undefined ? '/api/categories' : (`/api/categories/${id}` as '/api/categories/{id}'), {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(names),
  });

export const createCategory = (names: CategoryNames) => send('POST', names);
export const updateCategory = (id: number, names: CategoryNames) => send('PUT', names, id);
export const deleteCategory = (id: number) =>
  apiFetch<void>(`/api/categories/${id}` as '/api/categories/{id}', { method: 'DELETE' });
