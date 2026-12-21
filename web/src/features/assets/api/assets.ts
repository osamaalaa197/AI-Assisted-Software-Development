// Assets API: the form (api-contract /assets, /assets/nearby, /config; T-08, T-09) and the list (`GET /assets`, T-12).
// The only place the assets screens call the HTTP client.
import { apiFetch } from '../../../shared/api/client';
import type { components } from '../../../shared/api/schema';
import { PAGE_SIZE, toQuery, type Filters } from '../lib/filters';

// ---- Form (T-09) ----
type AssetDto = components['schemas']['AssetResponse'];
/** DTO `Asset`; ids, coordinates and `version` narrowed to numbers (the generator allows numeric strings). */
export type Asset = Omit<AssetDto, 'id' | 'lat' | 'lng' | 'version' | 'category'> & {
  id: number;
  lat: number;
  lng: number;
  version: number;
  category: { id: number; nameAr: string; nameEn: string };
};
/** API enum values (data-model, `ck_assets_status`), each with the key of its label and shape in the UI strings. */
export type Status = 'GOOD' | 'NEEDS_MAINTENANCE' | 'OUT_OF_SERVICE';
export const STATUSES: { value: Status; label: 'GOOD' | 'MAINT' | 'OUT' }[] = [
  { value: 'GOOD', label: 'GOOD' },
  { value: 'NEEDS_MAINTENANCE', label: 'MAINT' },
  { value: 'OUT_OF_SERVICE', label: 'OUT' },
];

export const assetKey = (id: number) => ['assets', id] as const;

export const fetchAsset = (id: number) => apiFetch<Asset>(`/api/assets/${id}` as '/api/assets/{id}');

/** Multipart body (api-contract POST /assets); the browser sets the boundary, so no Content-Type here. */
export const createAsset = (body: FormData) => apiFetch<Asset>('/api/assets', { method: 'POST', body });
export const updateAsset = (id: number, body: FormData) =>
  apiFetch<Asset>(`/api/assets/${id}` as '/api/assets/{id}', { method: 'PUT', body });

/** GET /assets/nearby without `categoryId`: only the inside-the-Kingdom answer is used here (T-09 Q6). */
export type Nearby = { insideKsa: boolean };
export const fetchInsideKsa = (lat: number, lng: number) =>
  apiFetch<Nearby>(`/api/assets/nearby?lat=${lat}&lng=${lng}`);

/** The category list as the form's select needs it (same endpoint and cache key as the categories screen). */
export type CategoryOption = { id: number; nameAr: string; nameEn: string };
export const CATEGORIES_KEY = ['categories'] as const;
export const fetchCategories = () => apiFetch<CategoryOption[]>('/api/categories');

/** GET /api/config — the tile URL the map needs (T-09 Q1). */
export type AppConfig = { tileUrl: string };
export const CONFIG_KEY = ['config'] as const;
export const fetchConfig = () => apiFetch<AppConfig>('/api/config');

// ---- List (T-12) ----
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

/** GET /assets/nearby with a category (T-10, api-contract v1.5): the same-category warning list around a point. */
export type NearbyAnswer = components['schemas']['NearbyResponse'];
export const fetchNearby = (lat: number, lng: number, categoryId: number, excludeId: number | null) => {
  const query = new URLSearchParams({ lat: String(lat), lng: String(lng), categoryId: String(categoryId) });
  if (excludeId !== null) query.set('excludeId', String(excludeId));
  return apiFetch<NearbyAnswer>(`/api/assets/nearby?${query.toString()}`);
};
export type NearbyItem = NearbyAnswer['nearby'][number];
// ---- Details and archive (T-11) ----
/** DELETE /assets/{id}: archive (FR-14). The version from GET travels in `If-Match` (task-specs T-11 Q5, D-57). */
export const archiveAsset = (id: number, version: number) =>
  apiFetch<void>(`/api/assets/${id}` as '/api/assets/{id}', { method: 'DELETE', headers: { 'If-Match': String(version) } });

/**
 * The signed-in user's role for the details page's actions: GET /api/auth/me under the session's own cache key, so
 * the answer is shared with the header and the guard. The server enforces every role rule (FR-02).
 */
export const SESSION_ROLE_KEY = ['auth', 'me'] as const;
export const fetchSessionRole = () => apiFetch<{ role: 'ADMIN' | 'VIEWER' }>('/api/auth/me');

// ---- Map (T-13) ----
/** One active asset on the map: api-contract `GET /assets/points` rows `[id, lat, lng, status, categoryId]`. */
export type MapPoint = { id: number; lat: number; lng: number; status: Status; categoryId: number };
export const POINTS_KEY = ['assets', 'points'] as const;
/** The map asks with the list's filters and no page (api-contract v1.3: same filters, no paging). */
export const fetchPoints = async (filters: Filters): Promise<MapPoint[]> => {
  const query = toQuery({ ...filters, page: 1 }).toString();
  const rows = await apiFetch<unknown[][]>(query ? `/api/assets/points?${query}` : '/api/assets/points');
  return rows.map(([id, lat, lng, status, categoryId]) => ({
    id: Number(id), lat: Number(lat), lng: Number(lng), status: status as Status, categoryId: Number(categoryId),
  }));
};

/** The map's results column holds at most this many rows: pages 1–5 of the list (task-specs T-13 Q14). */
export const COLUMN_LIMIT = 100;
export const COLUMN_KEY = ['assets', 'column'] as const;
export async function fetchColumn(filters: Filters): Promise<AssetPage> {
  const first = await fetchAssets({ ...filters, page: 1 });
  const pages = Math.min(Math.ceil(COLUMN_LIMIT / PAGE_SIZE), Math.ceil(first.total / PAGE_SIZE));
  const rest = await Promise.all(Array.from({ length: Math.max(pages - 1, 0) }, (_, i) => fetchAssets({ ...filters, page: i + 2 })));
  return { items: [first, ...rest].flatMap((page) => page.items).slice(0, COLUMN_LIMIT), total: first.total, page: 1 };
}
