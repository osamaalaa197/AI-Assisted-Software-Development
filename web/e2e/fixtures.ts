// T-17 fixtures: API set-up helpers for the cross-screen E2E (TC-033, TC-046, TC-065). Everything is created through the
// API with the antiforgery header, as the browser does (ADR-007); names are unique per run because the tests share one
// database and run in parallel.
import { expect, type Page } from '@playwright/test';

export const unique = (prefix: string) => `${prefix} ${Math.random().toString(36).slice(2, 10)}`;
export const RIYADH = { lat: 24.7136, lng: 46.6753 };
export const JEDDAH = { lat: 21.4858, lng: 39.1925 };
const METRES_PER_DEGREE = 111_320;

/** A point `metres` from Riyadh on a 45° bearing (both coordinates move). */
export function offset(metres: number) {
  const radians = Math.PI / 4;
  return {
    lat: RIYADH.lat + (metres * Math.cos(radians)) / METRES_PER_DEGREE,
    lng: RIYADH.lng + (metres * Math.sin(radians)) / (METRES_PER_DEGREE * Math.cos((RIYADH.lat * Math.PI) / 180)),
  };
}

/** Markup that would set `window.__xss` if the page ever turned text into HTML (TC-065). */
export const hostile = (label: string) => `<img src=x onerror=window.__xss=1> ${label}`;
export const hostileScript = (label: string) => `<script>window.__xss=1</script> ${label}`;

export async function xsrf(page: Page): Promise<string> {
  await page.request.get('/api/auth/antiforgery');
  const cookie = (await page.context().cookies()).find((c) => c.name === 'XSRF-TOKEN');
  if (!cookie) throw new Error('no XSRF-TOKEN cookie');
  return decodeURIComponent(cookie.value);
}

export type Category = { id: number; nameAr: string; nameEn: string };
export async function createCategory(page: Page, names?: { nameAr: string; nameEn: string }): Promise<Category> {
  const body = names ?? { nameAr: unique('تصنيف'), nameEn: unique('Category') };
  const response = await page.request.post('/api/categories', { data: body, headers: { 'X-XSRF-TOKEN': await xsrf(page) } });
  expect(response.status(), 'category created through the API').toBe(201);
  return { ...body, id: ((await response.json()) as { id: number }).id };
}

export type Created = { id: number; assetNumber: string; name: string; version: number };
export async function createAsset(
  page: Page,
  categoryId: number,
  name: string,
  point: { lat: number; lng: number } = RIYADH,
  extra: { status?: string; notes?: string } = {},
): Promise<Created> {
  const response = await page.request.post('/api/assets', {
    multipart: {
      name,
      categoryId: String(categoryId),
      status: extra.status ?? 'GOOD',
      lat: String(point.lat),
      lng: String(point.lng),
      ...(extra.notes ? { notes: extra.notes } : {}),
    },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status(), `create ${name}`).toBe(201);
  const created = (await response.json()) as Omit<Created, 'name'>;
  return { ...created, name };
}

export async function changeStatus(page: Page, asset: Created, categoryId: number, status: string) {
  const response = await page.request.put(`/api/assets/${asset.id}`, {
    multipart: {
      name: asset.name,
      categoryId: String(categoryId),
      status,
      lat: String(RIYADH.lat),
      lng: String(RIYADH.lng),
      version: String(asset.version),
    },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status(), 'status change through the API').toBe(200);
}

export async function archiveAsset(page: Page, asset: Created) {
  const response = await page.request.delete(`/api/assets/${asset.id}`, {
    headers: { 'X-XSRF-TOKEN': await xsrf(page), 'If-Match': String(asset.version) },
  });
  expect(response.status(), 'archive through the API').toBe(204);
}

export async function createViewer(page: Page, fullName: string) {
  const username = `e2e.${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}`;
  const response = await page.request.post('/api/users', {
    data: { fullName, username, role: 'VIEWER', password: 'e2e-pass-123' },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status(), 'user created through the API').toBe(201);
  return { username, fullName };
}

/** Fails the test when a script ran (alert dialog or the probe variable) or markup became an element (TC-065). */
export function watchForScripts(page: Page) {
  const dialogs: string[] = [];
  page.on('dialog', (dialog) => {
    dialogs.push(dialog.message());
    void dialog.dismiss();
  });
  return async () => {
    expect(dialogs, 'alert dialogs').toEqual([]);
    expect(await page.evaluate(() => (window as unknown as { __xss?: number }).__xss), 'window.__xss probe').toBeUndefined();
    await expect(page.locator('img[src="x"]'), 'an <img src=x> created from text').toHaveCount(0);
    await expect(page.locator('main script, .leaflet-popup script, .prox script, dialog script'), 'a <script> created from text').toHaveCount(0);
  };
}
