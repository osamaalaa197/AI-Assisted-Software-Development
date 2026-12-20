// SCR-08 proximity panel inside the asset form on the real stack (T-10 part 2; task-specs T-10 Q3, Q4, Q6, Q9).
// TC-040 (UI): the edit form of an asset with a same-category neighbour at 4 m lists its number, name and distance and
// highlights the neighbour on the map; the panel's "Open" link opens in a new tab. TC-041 (UI): with the warning shown
// the admin can save without a reason, and can cancel. TC-045 (E2E): the check excludes the asset itself and runs
// again when the category or the location changes. Coordinates are offsets from Riyadh (bearing 45°, metres), enough
// for the 4 m and 60 m cases; the exact 9.9 m and 10.0 m fixtures are checked by the API tests (TC-040–TC-044).
import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { LANGS, strings, text, useLang, type Lang } from './support';

const unique = (prefix: string) => `${prefix} ${Math.random().toString(36).slice(2, 10)}`;
const RIYADH = { lat: 24.7136, lng: 46.6753 };
const METRES_PER_DEGREE = 111_320;

/** A point `metres` from Riyadh on a 45° bearing (lat and lng both move, so swapped coordinates find nothing). */
function offset(metres: number) {
  const radians = Math.PI / 4;
  return {
    lat: RIYADH.lat + (metres * Math.cos(radians)) / METRES_PER_DEGREE,
    lng: RIYADH.lng + (metres * Math.sin(radians)) / (METRES_PER_DEGREE * Math.cos((RIYADH.lat * Math.PI) / 180)),
  };
}

async function xsrf(page: Page): Promise<string> {
  await page.request.get('/api/auth/antiforgery');
  return (await page.context().cookies()).find((c) => c.name === 'XSRF-TOKEN')?.value ?? '';
}

async function createCategory(page: Page) {
  const names = { nameAr: unique('تصنيف'), nameEn: unique('Street light') };
  const response = await page.request.post('/api/categories', { data: names, headers: { 'X-XSRF-TOKEN': await xsrf(page) } });
  expect(response.status(), 'category created through the API').toBe(201);
  return { ...names, id: ((await response.json()) as { id: number }).id };
}

type Created = { id: number; assetNumber: string; name: string };
async function createAsset(page: Page, categoryId: number, point: { lat: number; lng: number }, name = unique('Asset')) {
  const response = await page.request.post('/api/assets', {
    multipart: { name, categoryId: String(categoryId), status: 'GOOD', lat: String(point.lat), lng: String(point.lng) },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status(), 'asset created through the API').toBe(201);
  return (await response.json()) as Created;
}

async function axeClean(page: Page) {
  const result = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();
  expect(result.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)).toEqual([]);
}

const errors = (lang: Lang) => strings[lang].errors as Record<string, string>;
const panel = (page: Page) => page.locator('.prox');
const nearbyResponse = (page: Page) => page.waitForResponse((r) => r.url().includes('/api/assets/nearby') && r.url().includes('categoryId=') && r.status() === 200);
const nearbyResponseFor = (page: Page, categoryId: number, moved = false) =>
  page.waitForResponse((r) => {
    if (!r.url().includes('/api/assets/nearby') || r.status() !== 200) return false;
    const query = new URL(r.url()).searchParams;
    return query.get('categoryId') === String(categoryId) && (!moved || Number(query.get('lng')) !== RIYADH.lng);
  });

for (const lang of LANGS) {
  test(`TC040_panel_lists_number_name_and_distance_and_highlights_the_neighbour_on_the_map_${lang}`, async ({ page }) => {
    const category = await createCategory(page);
    const neighbour = await createAsset(page, category.id, offset(4), unique('Neighbour'));
    const subject = await createAsset(page, category.id, RIYADH);
    await useLang(page, lang);
    const answered = nearbyResponse(page);

    await page.goto(`/assets/${subject.id}/edit`);

    await answered; // the check runs on load for a saved location (T-10 Q4)
    await expect(panel(page)).toContainText(neighbour.assetNumber);
    await expect(panel(page)).toContainText(neighbour.name);
    await expect(panel(page)).toContainText(/[0-9٠-٩]+[.٫][0-9٠-٩]/); // one decimal place, localised digits
    await expect(page.locator('#pickmap .near-marker')).toHaveCount(1);
    const open = panel(page).getByRole('link', { name: new RegExp((errors(lang).proxNewTab as string).replace(/[()]/g, '\\$&')) });
    await expect(open).toHaveAttribute('target', '_blank');
    await expect(open).toHaveAttribute('rel', /noopener/);
    await axeClean(page);
  });

  test(`TC041_the_warning_never_blocks_a_save_and_cancel_leaves_the_form_${lang}`, async ({ page }) => {
    const category = await createCategory(page);
    const twin = await createAsset(page, category.id, RIYADH); // the same exact coordinates: 0 m
    const subject = await createAsset(page, category.id, RIYADH);
    await useLang(page, lang);

    await page.goto(`/assets/${subject.id}/edit`);
    await expect(panel(page)).toContainText(twin.assetNumber);
    await page.getByRole('button', { name: text(lang, 'save') }).click();
    await expect(page).toHaveURL(new RegExp(`/assets/${subject.id}$`)); // saved without a reason

    await page.goto(`/assets/${subject.id}/edit`);
    await expect(panel(page)).toContainText(twin.assetNumber);
    await page.getByRole('link', { name: text(lang, 'cancel') }).click();
    await expect(page).toHaveURL(new RegExp(`/assets/${subject.id}$`));
  });

  test(`TC045_the_check_never_lists_the_asset_itself_and_reruns_on_category_and_location_change_${lang}`, async ({ page }) => {
    const first = await createCategory(page);
    const second = await createCategory(page);
    const neighbour = await createAsset(page, first.id, offset(4), unique('Neighbour'));
    const subject = await createAsset(page, first.id, RIYADH, unique('Subject'));
    await useLang(page, lang);

    const onLoad = nearbyResponse(page);
    await page.goto(`/assets/${subject.id}/edit`);
    const loaded = await onLoad;
    expect(new URL(loaded.url()).searchParams.get('excludeId')).toBe(String(subject.id));
    await expect(panel(page)).toContainText(neighbour.assetNumber);
    await expect(panel(page)).not.toContainText(subject.assetNumber);

    // Category change: the check runs again for the new category, which has no assets here.
    const onCategory = nearbyResponseFor(page, second.id);
    await page.getByRole('combobox', { name: text(lang, 'cat') }).selectOption(String(second.id));
    await onCategory;
    await expect(panel(page)).toContainText((strings[lang].proxNone as string), { timeout: 10_000 });
    await expect(page.locator('#pickmap .near-marker')).toHaveCount(0);

    // Location change: a click 300 px right of the centre places the marker there (about 350 m away); the check
    // runs again for the new point and, being out of reach, finds nothing.
    const onBack = nearbyResponseFor(page, first.id); // registered before the change: the answer can arrive first
    await page.getByRole('combobox', { name: text(lang, 'cat') }).selectOption(String(first.id));
    await onBack;
    await expect(panel(page)).toContainText(neighbour.assetNumber, { timeout: 10_000 });
    const box = await page.locator('#pickmap').boundingBox();
    const onMove = nearbyResponseFor(page, first.id, true);
    await page.mouse.click(box!.x + box!.width / 2 + 300, box!.y + box!.height / 2);
    await onMove;
    await expect(panel(page)).toContainText((strings[lang].proxNone as string));
  });
}
