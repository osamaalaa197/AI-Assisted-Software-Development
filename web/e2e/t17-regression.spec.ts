// T-17 part 2 (automated regression on Chrome, Edge and Firefox; the cross-screen projects run it after the other tests
// because it creates a category and assets).
// TC-072 (smoke, E part): sign in, register an asset with a photo and a location, find it by search, see it on the map.
// TC-070: the same key flows at 390 px width (register, search, map, details) with no horizontal overflow.
// TC-080: no service worker or offline cache is registered; when the network drops the screen shows the error state
// with Retry, and Retry loads the data once the network is back.
// Names are unique per run: the database is shared by every test.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { expect, test, type Page } from '@playwright/test';
import { createCategory, unique } from './fixtures';
import { ADMIN, expectNoAxeViolations, SIGNED_OUT, strings, text, useLang } from './support';

const PHOTO = readFileSync(join(dirname(fileURLToPath(import.meta.url)), 'tiles/blank-256.png'));
const errors = strings.en.errors as Record<string, string>;
const overflow = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

/** Register an asset through the form (photo and the map centre as the location); returns its details URL id. */
async function registerThroughTheForm(page: Page, name: string, categoryId: number) {
  await page.goto('/assets/new');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('en', 'newAsset'));
  await expect(page.locator('#pickmap .leaflet-tile-pane')).toBeAttached();
  await page.getByLabel(text('en', 'name')).fill(name);
  await page.getByLabel(text('en', 'cat')).selectOption(String(categoryId));
  await page.getByTestId('photo-input').setInputFiles({ name: 'photo.png', mimeType: 'image/png', buffer: PHOTO });
  await expect(page.getByRole('img', { name: text('en', 'photo') })).toHaveAttribute('src', /^data:image\/png/);
  await page.getByRole('button', { name: text('en', 'placeCenter') }).click();
  await expect(page.locator('.coords')).toHaveText(/^\d+\.\d{6}, \d+\.\d{6}$/);
  await page.getByRole('button', { name: text('en', 'save') }).click();
  await expect(page).toHaveURL(/\/assets\/\d+$/);
  return Number(new URL(page.url()).pathname.split('/')[2]);
}

async function searchAndMap(page: Page, name: string, categoryId: number) {
  await page.goto('/assets');
  await page.getByRole('searchbox', { name: text('en', 'search') }).fill(name);
  const narrow = (page.viewportSize()?.width ?? 1366) < 600;
  // Wide screens show the table, narrow ones the cards (both are in the page, one is hidden).
  await expect(page.locator(narrow ? 'main .rcard' : 'main table tbody tr').filter({ hasText: name }).first()).toBeVisible();
  if (narrow) expect(await overflow(page), 'list at 390 px').toBeLessThanOrEqual(0);

  await page.goto(`/map?categoryIds=${categoryId}`);
  const map = page.getByRole('region', { name: text('en', 'map') });
  await expect(map).toHaveAttribute('data-ready', 'true');
  await expect(map.locator('.mk')).toHaveCount(1);
  if (narrow) expect(await overflow(page), 'map at 390 px').toBeLessThanOrEqual(0);
}

test.describe('TC072 smoke', () => {
  test.use({ storageState: SIGNED_OUT });
  test('TC072_sign_in_register_with_photo_and_location_search_and_map', async ({ page }) => {
    await useLang(page, 'en');
    await page.goto('/login');
    await page.getByLabel(text('en', 'username')).fill(ADMIN.username);
    await page.getByLabel(text('en', 'password')).fill(ADMIN.password);
    await page.getByRole('button', { name: text('en', 'signin'), exact: true }).click();
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('en', 'dashboard'));

    const cat = await createCategory(page);
    const name = unique('Smoke');
    await registerThroughTheForm(page, name, cat.id);
    await expect(page.getByRole('heading', { level: 1 })).toContainText(name);
    await searchAndMap(page, name, cat.id);
    await expectNoAxeViolations(page);
  });
});

test.describe('TC070 key flows at 390 px', () => {
  test.use({ viewport: { width: 390, height: 844 } });
  test('TC070_register_search_map_and_details_fit_390_px', async ({ page }) => {
    await useLang(page, 'en');
    const cat = await createCategory(page);
    const name = unique('Narrow');
    await page.goto('/assets/new');
    expect(await overflow(page), 'form at 390 px').toBeLessThanOrEqual(0);
    const id = await registerThroughTheForm(page, name, cat.id);
    await expect(page.getByRole('heading', { level: 1 })).toContainText(name);
    expect(await overflow(page), `details of ${id} at 390 px`).toBeLessThanOrEqual(0);
    await searchAndMap(page, name, cat.id);
  });
});

test.describe('TC080 online only', () => {
  test('TC080_no_service_worker_or_cache_and_the_error_state_offers_retry', async ({ page, context }) => {
    await useLang(page, 'en');
    await page.goto('/categories');
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    const registrations = await page.evaluate(async () => (await navigator.serviceWorker?.getRegistrations())?.length ?? 0);
    const caches = await page.evaluate(async () => (await globalThis.caches?.keys())?.length ?? 0);
    expect({ registrations, caches, workers: context.serviceWorkers().length }).toEqual({ registrations: 0, caches: 0, workers: 0 });

    // The network drops: the data request fails, the screen says so and offers Retry.
    await page.route('**/api/categories', (route) => route.abort('connectionfailed'));
    await page.goto('/categories');
    const alert = page.getByRole('alert');
    await expect(alert).toContainText(errors.network!);
    // The network is back: Retry loads the screen.
    await page.unroute('**/api/categories');
    await alert.getByRole('button', { name: errors.retry! }).click();
    await expect(alert).toHaveCount(0);
    await expect(page.locator('main table, main .rcard').first()).toBeVisible();
  });
});

// T-17 diagnostic (no TC id, measurement only, never asserts): the /categories overflow suspected at 390 px in the
// TC-081 report. Attaches the page widths, the elements that reach past the viewport and a full-page screenshot.
test.describe('T-17 diagnostic: /categories at 390 px (measurement only)', () => {
  test.use({ viewport: { width: 390, height: 844 } });
  for (const lang of ['ar', 'en'] as const) {
    test(`DIAG_categories_overflow_390_${lang}`, async ({ page }, testInfo) => {
      await useLang(page, lang);
      await page.goto('/categories');
      await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
      await page.waitForLoadState('networkidle');
      const measured = await page.evaluate(() => {
        const root = document.documentElement;
        const beyond = [...document.querySelectorAll('body *')]
          .map((el) => ({ el, r: el.getBoundingClientRect() }))
          .filter(({ r }) => r.width > 0 && (r.right > root.clientWidth + 0.5 || r.left < -0.5))
          .slice(0, 10)
          .map(({ el, r }) => ({
            tag: el.tagName.toLowerCase(),
            cls: String(el.getAttribute('class') ?? '').slice(0, 80),
            left: Math.round(r.left),
            right: Math.round(r.right),
            width: Math.round(r.width),
          }));
        return {
          dir: root.dir,
          scrollWidth: root.scrollWidth,
          clientWidth: root.clientWidth,
          innerWidth: window.innerWidth,
          overflowPx: root.scrollWidth - root.clientWidth,
          beyond,
        };
      });
      await testInfo.attach(`overflow-categories-${lang}-390.json`, { body: JSON.stringify(measured, null, 2), contentType: 'application/json' });
      await testInfo.attach(`categories-${lang}-390-full.png`, { body: await page.screenshot({ fullPage: true }), contentType: 'image/png' });
    });
  }
});
