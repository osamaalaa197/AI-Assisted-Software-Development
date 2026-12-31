// SCR-05 details and SCR-07 archive on the real stack (T-11 part 2). TC-034 (E part: details show the photo or
// "no photo"), TC-046 (E: the delete dialog names the asset; after confirm it is gone from the list and the list shows
// the deleted toast), TC-048 (an archived asset opens the 404 page), TC-049 (admin and Viewer see the fields; the
// Viewer sees no actions), TC-065 (markup in the name is text on the details page and in the dialog). axe is clean on
// the details page and in the dialog. Fixtures are created through the API; names are unique per run.
import { expect, test, type Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { expectNoAxeViolations, fakeSession, LANGS, text, useLang, waitForDialogSettled, type Lang } from './support';

const unique = (prefix: string) => `${prefix} ${Math.random().toString(36).slice(2, 10)}`;
const RIYADH = { lat: '24.7136', lng: '46.6753' };
const PHOTO = readFileSync(fileURLToPath(new URL('tiles/blank-256.png', import.meta.url)));

/** Writes through the API with the antiforgery header, as the browser does (ADR-007). */
async function xsrf(page: Page): Promise<string> {
  await page.request.get('/api/auth/antiforgery');
  const cookie = (await page.context().cookies()).find((c) => c.name === 'XSRF-TOKEN');
  if (!cookie) throw new Error('no XSRF-TOKEN cookie');
  return cookie.value;
}

async function createCategory(page: Page): Promise<number> {
  const response = await page.request.post('/api/categories', {
    data: { nameAr: unique('فئة'), nameEn: unique('Category') },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status()).toBe(201);
  return (await response.json()).id as number;
}

async function createAsset(page: Page, categoryId: number, name: string, withPhoto: boolean) {
  const response = await page.request.post('/api/assets', {
    multipart: {
      name,
      categoryId: String(categoryId),
      status: 'GOOD',
      lat: RIYADH.lat,
      lng: RIYADH.lng,
      notes: 'Near the gate',
      ...(withPhoto ? { photo: { name: 'photo.png', mimeType: 'image/png', buffer: PHOTO } } : {}),
    },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status()).toBe(201);
  return (await response.json()) as { id: number; assetNumber: string; version: number };
}

test.describe('details and archive', () => {
  for (const lang of LANGS) {
    test(`TC034_TC046_TC049_admin_opens_details_then_archives_and_returns_to_the_list_${lang}`, async ({ page }) => {
      await useLang(page, lang as Lang);
      const categoryId = await createCategory(page);
      const name = unique('Lamp');
      const asset = await createAsset(page, categoryId, name, true);

      await page.goto(`/assets/${asset.id}`);
      await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
      await expect(page.getByRole('img', { name: text(lang, 'photo') })).toBeVisible(); // TC-034: the photo
      await expect(page.getByRole('link', { name: text(lang, 'edit') })).toHaveAttribute('href', `/assets/${asset.id}/edit`);
      await expectNoAxeViolations(page);

      await page.getByRole('button', { name: text(lang, 'del') }).first().click();
      const dialog = page.getByRole('dialog', { name: text(lang, 'delQ') });
      await expect(dialog.getByText(name)).toBeVisible(); // TC-046: the dialog names the asset
      await expect(dialog.getByText(asset.assetNumber)).toBeVisible();
      await waitForDialogSettled(dialog); // the 0.2 s fade-in gave axe a blended colour on WebKit (T-17 round 4)
      await expectNoAxeViolations(page);
      await page.keyboard.press('Enter'); // focus is on Delete: Enter = confirm (ui-spec §13)

      await expect(page).toHaveURL(/\/assets$/);
      await expect(page.getByRole('status')).toContainText(text(lang, 'deleted').replace('{{n}}', asset.assetNumber));
      await page.reload();
      await expect(page.getByRole('row').filter({ hasText: name })).toHaveCount(0); // gone from the list
    });
  }

  test('TC048_an_archived_asset_opens_the_404_page', async ({ page }) => {
    await useLang(page, 'en');
    const categoryId = await createCategory(page);
    const asset = await createAsset(page, categoryId, unique('Archived'), false);
    const response = await page.request.delete(`/api/assets/${asset.id}`, {
      headers: { 'X-XSRF-TOKEN': await xsrf(page), 'If-Match': String(asset.version) },
    });
    expect(response.status()).toBe(204);

    await page.goto(`/assets/${asset.id}`);
    await expect(page.getByText(text('en', 'notFound'))).toBeVisible();
    await expect(page.getByRole('main').getByRole('link', { name: text('en', 'assets') })).toHaveAttribute('href', '/assets');
  });

  test('TC049_viewer_sees_the_fields_and_no_actions', async ({ page }) => {
    await useLang(page, 'en');
    const categoryId = await createCategory(page);
    const asset = await createAsset(page, categoryId, unique('Viewed'), false);
    await fakeSession(page, { id: 2, fullName: 'Viewer', username: 'viewer', role: 'VIEWER' }); // UI-only check (T-05 Q1)

    await page.goto(`/assets/${asset.id}`);
    await expect(page.getByText('Near the gate')).toBeVisible();
    await expect(page.getByRole('link', { name: text('en', 'edit') })).toHaveCount(0);
    await expect(page.getByRole('button', { name: text('en', 'del') })).toHaveCount(0);
  });

  test('TC065_markup_in_the_name_is_shown_as_text_on_details_and_in_the_dialog', async ({ page }) => {
    await useLang(page, 'en');
    const categoryId = await createCategory(page);
    const hostile = '<img src=x onerror=alert(1)>';
    const asset = await createAsset(page, categoryId, hostile, false);

    await page.goto(`/assets/${asset.id}`);
    await expect(page.getByRole('heading', { level: 1, name: hostile })).toBeVisible();
    await expect(page.locator('img[src="x"]')).toHaveCount(0);
    await page.getByRole('button', { name: text('en', 'del') }).first().click();
    await expect(page.getByRole('dialog').getByText(hostile)).toBeVisible();
    await expect(page.locator('dialog img[src="x"]')).toHaveCount(0);
  });
});
