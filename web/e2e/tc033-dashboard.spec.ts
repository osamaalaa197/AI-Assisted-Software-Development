// T-14 part 2 — the dashboard case of TC-033 (a status change shows in the counts) and the 390 px row size
// (RV-AR-10). The setup creates its own category and asset through the API; the status change goes through the
// existing PUT /api/assets/{id} (T-08), as the asset form sends it. Tests run in parallel on a shared database, so
// the counts are checked against the API's numbers at the same moment, not against fixed values.
import { expect, test, type Page } from '@playwright/test';
import { expectNoAxeViolations, text, useLang } from './support';

const unique = (prefix: string) => `${prefix} ${Math.random().toString(36).slice(2, 10)}`;

async function xsrf(page: Page) {
  await page.request.get('/api/auth/antiforgery');
  const cookie = (await page.context().cookies()).find((c) => c.name === 'XSRF-TOKEN');
  return decodeURIComponent(cookie?.value ?? '');
}

async function createCategory(page: Page) {
  const response = await page.request.post('/api/categories', {
    data: { nameAr: unique('تصنيف لوحة'), nameEn: unique('Dash cat') },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status()).toBe(201);
  return (await response.json()) as { id: number };
}

async function createAsset(page: Page, categoryId: number, name: string) {
  const response = await page.request.post('/api/assets', {
    multipart: { name, categoryId: String(categoryId), status: 'GOOD', lat: '24.7136', lng: '46.6753' },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status(), `create ${name}`).toBe(201);
  return (await response.json()) as { id: number; name: string; version: number };
}

type Counts = { total: number; byStatus: Record<string, number> };
const apiCounts = async (page: Page) => (await (await page.request.get('/api/dashboard')).json()) as Counts;

/** The number in the status row whose label is `label` (EN digits, grouping commas removed). */
async function shownStatusCount(page: Page, label: string) {
  const row = page.getByRole('list', { name: text('en', 'bySt') }).getByRole('listitem').filter({ hasText: label });
  return Number((await row.locator('b').textContent())!.replace(/,/g, ''));
}

test('TC033_dashboard_shows_a_status_change_in_the_counts', async ({ page }) => {
  await useLang(page, 'en');
  const category = await createCategory(page);
  const asset = await createAsset(page, category.id, unique('Dash asset'));

  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('en', 'dashboard'));
  const before = await apiCounts(page);
  await expect.poll(() => shownStatusCount(page, text('en', 'MAINT'))).toBeGreaterThanOrEqual((before.byStatus.NEEDS_MAINTENANCE ?? 0));

  // The status change: the same PUT the asset form sends (T-08), with the version read first.
  const put = await page.request.put(`/api/assets/${asset.id}`, {
    multipart: {
      name: asset.name, categoryId: String(category.id), status: 'NEEDS_MAINTENANCE',
      lat: '24.7136', lng: '46.6753', version: String(asset.version),
    },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(put.status()).toBe(200);

  await page.getByRole('button', { name: text('en', 'refresh') }).click();
  const after = await apiCounts(page);
  expect((after.byStatus.NEEDS_MAINTENANCE ?? 0)).toBeGreaterThanOrEqual((before.byStatus.NEEDS_MAINTENANCE ?? 0) + 1);
  await expect.poll(() => shownStatusCount(page, text('en', 'MAINT'))).toBe((after.byStatus.NEEDS_MAINTENANCE ?? 0));
  await expect.poll(() => shownStatusCount(page, text('en', 'GOOD'))).toBe((after.byStatus.GOOD ?? 0));
  await expectNoAxeViolations(page);
});

test('TC033_dashboard_rows_are_at_least_44px_tall_at_390px', async ({ page }) => {
  await useLang(page, 'en');
  await page.setViewportSize({ width: 390, height: 844 });
  await createCategory(page); // at least one category bar
  await page.goto('/');
  await expect(page.getByRole('list', { name: text('en', 'bySt') })).toBeVisible();

  const rows = page.getByRole('list', { name: text('en', 'bySt') }).getByRole('listitem')
    .or(page.getByRole('list', { name: text('en', 'byCat') }).getByRole('listitem'));
  const count = await rows.count();
  expect(count).toBeGreaterThanOrEqual(4);
  for (let i = 0; i < count; i += 1) {
    const box = await rows.nth(i).boundingBox();
    expect(box!.height, `row ${i}`).toBeGreaterThanOrEqual(44);
  }
  await expect(page.getByRole('button', { name: text('en', 'refresh') })).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
});
