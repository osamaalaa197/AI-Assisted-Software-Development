// Assets API for the form (api-contract /assets, /assets/nearby; T-08, T-09). The only place the form calls the HTTP client.
import { apiFetch } from '../../../shared/api/client';
import type { components } from '../../../shared/api/schema';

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
