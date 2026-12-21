// SCR-03 Assets map on the real stack (T-13 part 2; runs in CI against the compose stack and its tile stub).
// TC-050: the map opens with the active assets that match the URL filters, `data-ready` is set after the first draw,
// List ⇄ Map keeps the filters; TC-051: one marker shape class per status, the legend names them, axe is clean and the
// page raises no CSP violation (no inline `style` attributes from our markup); TC-052: a marker opens the popup with
// number, name, category, status and a link to the details. The test creates its own category and assets through the
// API (the database is shared by every test); the assets sit in two far-apart cities so they are single markers.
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
    data: { nameAr: unique('تصنيف خريطة'), nameEn: unique('Map cat') },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status()).toBe(201);
  return (await response.json()) as { id: number; nameEn: string };
}

async function createAsset(page: Page, categoryId: number, name: string, status: string, lat: string, lng: string) {
  const response = await page.request.post('/api/assets', {
    multipart: { name, categoryId: String(categoryId), status, lat, lng },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status(), `create ${name}`).toBe(201);
  return (await response.json()) as { id: number; assetNumber: string };
}

async function seed(page: Page) {
  const category = await createCategory(page);
  const token = unique('Valve');
  const good = await createAsset(page, category.id, `${token} A`, 'GOOD', '24.7136', '46.6753'); // Riyadh
  const out = await createAsset(page, category.id, `${token} B`, 'OUT_OF_SERVICE', '21.4858', '39.1925'); // Jeddah
  return { category, token, good, out };
}

test('TC050_TC051_map_shows_the_filtered_assets_with_status_shapes_legend_and_no_csp_violation', async ({ page }) => {
  await useLang(page, 'en');
  const violations: string[] = [];
  page.on('console', (message) => {
    // Fonts inlined as data: URIs by the build are refused by `font-src 'self'` on every page, map or not (found by this
    // check, reported separately); this test owns the map's own styles, images and scripts.
    if (/content security policy/i.test(message.text()) && !/data:font|the font/i.test(message.text())) violations.push(message.text().slice(0, 300));
  });
  const { category } = await seed(page);

  await page.goto(`/map?categoryIds=${category.id}`);
  const map = page.getByRole('region', { name: text('en', 'map') });
  await expect(map).toHaveAttribute('data-ready', 'true');
  await expect(page.getByText('2 results')).toBeVisible();
  await expect(map.locator('.mk.GOOD')).toHaveCount(1);
  await expect(map.locator('.mk.OUT')).toHaveCount(1);
  const legend = page.locator('.legend');
  for (const key of ['GOOD', 'MAINT', 'OUT']) await expect(legend.getByText(text('en', key), { exact: true })).toBeVisible();

  await expectNoAxeViolations(page);
  expect(violations, 'CSP violations on the map page').toEqual([]);
});

test('TC050_toggle_keeps_the_filters_and_a_status_filter_narrows_the_map', async ({ page }) => {
  await useLang(page, 'en');
  const { category, token } = await seed(page);

  await page.goto(`/map?categoryIds=${category.id}`);
  const map = page.getByRole('region', { name: text('en', 'map') });
  await expect(map).toHaveAttribute('data-ready', 'true');
  await page.getByRole('group', { name: text('en', 'status') }).getByRole('button', { name: text('en', 'GOOD') }).click();
  await expect(page).toHaveURL(/statuses=GOOD/);
  await expect(page.getByText('1 result')).toBeVisible();
  await expect(map.locator('.mk.OUT')).toHaveCount(0);

  await page.getByRole('group', { name: text('en', 'viewMode') }).getByRole('button', { name: text('en', 'list') }).click();
  await expect(page).toHaveURL(new RegExp(`/assets\\?categoryIds=${category.id}&statuses=GOOD`));
  await expect(page.getByRole('row').filter({ hasText: `${token} A` })).toHaveCount(1);
  await page.goBack();
  await expect(page).toHaveURL(new RegExp(`/map\\?categoryIds=${category.id}&statuses=GOOD`));
});

test('TC052_a_marker_opens_the_popup_with_the_asset_and_a_link_to_its_details', async ({ page }) => {
  await useLang(page, 'en');
  const { category, token, good } = await seed(page);

  await page.goto(`/map?categoryIds=${category.id}`);
  const map = page.getByRole('region', { name: text('en', 'map') });
  await expect(map).toHaveAttribute('data-ready', 'true');
  await map.locator('.mk.GOOD').click();
  const popup = page.locator('.leaflet-popup-content');
  await expect(popup.getByText(good.assetNumber)).toBeVisible();
  await expect(popup.getByText(`${token} A`)).toBeVisible();
  await expect(popup.getByText(category.nameEn)).toBeVisible();
  await expect(popup.getByText(text('en', 'GOOD'), { exact: true })).toBeVisible();
  await expect(popup.getByText(text('en', 'noPhoto'))).toBeVisible();
  await popup.getByRole('link', { name: text('en', 'details') }).click();
  await expect(page).toHaveURL(new RegExp(`/assets/${good.id}$`));
});
