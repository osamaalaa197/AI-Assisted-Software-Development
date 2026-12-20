// Assets list API (api-contract `GET /assets`, T-12). The only place the list screen calls the HTTP client.
import { apiFetch } from '../../../shared/api/client';
import type { components } from '../../../shared/api/schema';
import { toQuery, type Filters } from '../lib/filters';

/** DTO `AssetListItem`; ids narrowed to numbers (the generator allows numeric strings). */
export type AssetListItem = Omit<components['schemas']['AssetListItem'], 'id' | 'categoryId'> & { id: number; categoryId: number };
export type AssetPage = { items: AssetListItem[]; total: number; page: number };

export const ASSETS_KEY = ['assets', 'list'] as const;

export const fetchAssets = (filters: Filters) => {
  const query = toQuery(filters).toString();
  return apiFetch<AssetPage>(query ? `/api/assets?${query}` : '/api/assets');
};

/** Categories for the filter and the category column: `GET /categories` is open to every signed-in user (RoleMatrix). */
export type CategoryRef = { id: number; nameAr: string; nameEn: string };
export const CATEGORY_LIST_KEY = ['categories'] as const;
export const fetchCategoryList = () => apiFetch<CategoryRef[]>('/api/categories');
