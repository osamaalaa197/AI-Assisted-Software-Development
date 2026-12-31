// SCR-06 asset form on the real stack (T-09 part 3, task-specs "E2E registration end to end (AR + EN, 390 px)").
// TC-027: required fields block the save and each explains itself (name, category, location); then a full registration
// in Arabic and English at 390 px, no horizontal overflow (RV-AR-31), axe clean. TC-039: no location → blocked with
// "Select the asset location on the map". TC-036: a click places the marker, dragging it moves it, and every
// placement asks /assets/nearby without categoryId (tiles come from the stub, never a real server, ADR-006).
// TC-034 (form): the photo can be replaced and removed — checked through the thumbnail endpoint, as the details
// page is T-11. Names are unique per run: the database is shared by every test.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { LANGS, strings, text, useLang, type Lang } from './support';

const errors = (lang: Lang) => strings[lang].errors as Record<string, Record<string, string> | string>;
const unique = (prefix: string) => `${prefix} ${Math.random().toString(36).slice(2, 10)}`;
const PHOTO = readFileSync(join(dirname(fileURLToPath(import.meta.url)), 'tiles/blank-256.png'));

/** A category made through the API (the antiforgery token comes from the session's cookie, T-04). */
async function createCategory(page: Page) {
  await page.request.get('/api/auth/antiforgery');
  const token = (await page.context().cookies()).find((c) => c.name === 'XSRF-TOKEN')?.value ?? '';
  const names = { nameAr: unique('تصنيف'), nameEn: unique('Category') };
  const response = await page.request.post('/api/categories', { data: names, headers: { 'X-XSRF-TOKEN': token } });
  expect(response.status(), 'category created through the API').toBe(201);
  return { ...names, id: ((await response.json()) as { id: number }).id };
}

/** The picker's inside-KSA check: GET /api/assets/nearby with a location and no categoryId (T-09 Q6, `assets.ts` line 37). */
const isInsideKsaCheck = (url: string) => {
  const u = new URL(url);
  return u.pathname === '/api/assets/nearby' && u.searchParams.has('lat') && u.searchParams.has('lng') && !u.searchParams.has('categoryId');
};
const idOf = (page: Page) => Number(new URL(page.url()).pathname.split('/')[2]);
const coords = (page: Page) => page.locator('.coords');
const overflow = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

async function axeClean(page: Page) {
  const result = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();
  expect(result.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)).toEqual([]);
}

for (const lang of LANGS) {
  test(`TC027_required_fields_block_the_save_then_a_full_registration_succeeds_${lang}_390px`, async ({ page }) => {
    const category = await createCategory(page);
    const name = unique(lang === 'ar' ? 'أصل' : 'Asset');
    await useLang(page, lang);
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/assets/new');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(text(lang, 'newAsset'));
    await expect(page.locator('#pickmap .leaflet-tile-pane')).toBeAttached();
    expect(await overflow(page)).toBeLessThanOrEqual(0);
    await axeClean(page);

    // Blocked: the name, the category and the location each explain themselves; nothing is saved.
    await page.getByRole('button', { name: text(lang, 'save') }).click();
    const required = (errors(lang).REQUIRED as Record<string, string>);
    await expect(page.getByText(required.general!)).toHaveCount(2);
    await expect(page.getByText(required.location!)).toBeVisible();
    await expect(page.getByLabel(text(lang, 'name'))).toBeFocused();
    expect(new URL(page.url()).pathname).toBe('/assets/new');
    expect(await overflow(page)).toBeLessThanOrEqual(0);
    await axeClean(page);

    // Registered.
    await page.getByLabel(text(lang, 'name')).fill(name);
    await page.getByLabel(text(lang, 'cat')).selectOption(String(category.id));
    // The radios are visually hidden inside their tile: a user clicks the tile.
    await page.locator('.st-pick label').filter({ hasText: text(lang, 'MAINT') }).click();
    await expect(page.getByRole('radio', { name: text(lang, 'MAINT') })).toBeChecked();
    await page.getByLabel(text(lang, 'notes')).fill('E2E');
    // Placing the marker sends two checks in parallel: inside-KSA (no categoryId) and, with a category chosen, the
    // same-category proximity check. Their answers come in any order, so the test waits for the inside-KSA answer by its
    // URL and parameters, not for the first answer (T-17 round 8: run 51334417796 failed when the other one came first).
    const checked = page.waitForResponse((r) => isInsideKsaCheck(r.url()) && r.status() === 200);
    await page.getByRole('button', { name: text(lang, 'placeCenter') }).click();
    await checked;
    await expect(coords(page)).toHaveText(/^\d+\.\d{6}, \d+\.\d{6}$/);
    await page.getByRole('button', { name: text(lang, 'save') }).click();

    await expect(page).toHaveURL(/\/assets\/\d+$/);
    const saved = await (await page.request.get(`/api/assets/${idOf(page)}`)).json();
    expect(saved).toMatchObject({ name, status: 'NEEDS_MAINTENANCE', notes: 'E2E', hasPhoto: false, category: { id: category.id } });
    expect(saved.assetNumber).toMatch(/^AST-\d{6}$/);
    expect(saved.lat).toBeCloseTo(24.7136, 3);
  });
}

test('TC039_save_without_a_location_is_blocked_with_the_select_location_text', async ({ page }) => {
  const category = await createCategory(page);
  await useLang(page, 'en');
  await page.goto('/assets/new');
  await page.getByLabel(text('en', 'name')).fill(unique('No location'));
  await page.getByLabel(text('en', 'cat')).selectOption(String(category.id));

  await page.getByRole('button', { name: text('en', 'save') }).click();

  const message = (errors('en').REQUIRED as Record<string, string>).location!;
  await expect(page.getByRole('alert').filter({ hasText: message })).toBeVisible();
  await expect(page.getByLabel(text('en', 'tapMap'))).toBeFocused();
  expect(new URL(page.url()).pathname).toBe('/assets/new');
});

test('TC036_a_click_places_the_marker_and_dragging_it_updates_the_coordinates', async ({ page }) => {
  await useLang(page, 'en');
  await page.goto('/assets/new');
  const map = page.locator('#pickmap');
  await expect(map.locator('.leaflet-tile-pane')).toBeAttached();
  const box = (await map.boundingBox())!;
  const nearby = () => page.waitForResponse((r) => isInsideKsaCheck(r.url())); // no category chosen: only this check runs

  const first = nearby();
  await map.click({ position: { x: box.width / 2 + 20, y: box.height / 2 + 20 } });
  await first;
  await expect(page.locator('.pick-marker')).toHaveCount(1);
  await expect(coords(page)).toHaveText(/^\d+\.\d{6}, \d+\.\d{6}$/);
  const placed = await coords(page).innerText();

  const marker = page.locator('.pick-marker');
  const m = (await marker.boundingBox())!;
  const second = nearby();
  await page.mouse.move(m.x + m.width / 2, m.y + m.height / 2);
  await page.mouse.down();
  await page.mouse.move(m.x + m.width / 2 - 30, m.y + m.height / 2 - 30, { steps: 6 });
  await page.mouse.up();
  await second;

  await expect(page.locator('.pick-marker')).toHaveCount(1);
  expect(await coords(page).innerText()).not.toBe(placed);
  // Keyboard: Enter on the focused map places the marker at the centre.
  await map.focus();
  const third = nearby();
  await page.keyboard.press('Enter');
  await third;
  await expect(coords(page)).toHaveText(/^24\.7\d{5}, 46\.\d{6}$/);
});

test('TC034_a_photo_is_added_replaced_and_removed_through_the_form', async ({ page }) => {
  const category = await createCategory(page);
  await useLang(page, 'en');
  await page.goto('/assets/new');
  await page.getByLabel(text('en', 'name')).fill(unique('With photo'));
  await page.getByLabel(text('en', 'cat')).selectOption(String(category.id));
  await page.getByRole('button', { name: text('en', 'placeCenter') }).click();
  await page.getByTestId('photo-input').setInputFiles({ name: 'first.png', mimeType: 'image/png', buffer: PHOTO });
  await expect(page.getByRole('img', { name: text('en', 'photo') })).toHaveAttribute('src', /^data:image\/png/);
  await page.getByRole('button', { name: text('en', 'save') }).click();
  await expect(page).toHaveURL(/\/assets\/\d+$/);
  const id = idOf(page);
  expect((await page.request.get(`/api/assets/${id}/thumbnail`)).status()).toBe(200);

  // Replace: the saved photo shows in the form, a new file replaces it and the version moves on.
  await page.goto(`/assets/${id}/edit`);
  await expect(page.getByRole('img', { name: text('en', 'photo') })).toHaveAttribute('src', `/api/assets/${id}/thumbnail`);
  const before = ((await (await page.request.get(`/api/assets/${id}`)).json()) as { version: number }).version;
  await page.getByTestId('photo-input').setInputFiles({ name: 'second.png', mimeType: 'image/png', buffer: PHOTO });
  await page.getByRole('button', { name: text('en', 'save') }).click();
  await expect(page).toHaveURL(new RegExp(`/assets/${id}$`));
  const after = (await (await page.request.get(`/api/assets/${id}`)).json()) as { version: number; hasPhoto: boolean };
  expect(after.hasPhoto).toBe(true);
  expect(after.version).not.toBe(before);

  // Remove: focus goes to "Choose photo", saving removes the photo ("no photo").
  await page.goto(`/assets/${id}/edit`);
  await page.getByRole('button', { name: text('en', 'removePhoto') }).click();
  await expect(page.getByRole('button', { name: text('en', 'choosePhoto') })).toBeFocused();
  await page.getByRole('button', { name: text('en', 'save') }).click();
  await expect(page).toHaveURL(new RegExp(`/assets/${id}$`));
  expect(((await (await page.request.get(`/api/assets/${id}`)).json()) as { hasPhoto: boolean }).hasPhoto).toBe(false);
  expect((await page.request.get(`/api/assets/${id}/thumbnail`)).status()).toBe(404);
});
