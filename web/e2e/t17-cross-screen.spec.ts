// T-17 part 1 — the surfaces no earlier task checked (task-specs T-17 "Fixed decisions"):
//   TC-033  a status change shows in the list and in the map points (the dashboard case is in tc033-dashboard.spec.ts);
//   TC-046  an archived asset is gone from the list, the map, the search and the dashboard;
//   TC-065  markup in names, notes, category names and a user's full name is text in the lists, the map popup, the
//           cluster label and the proximity panel (details, dialogs and toasts are in tc034-tc049 and the unit tests).
// Fixtures are created through the API (the database is shared by every test); scoping is by the test's own category.
import { expect, test } from '@playwright/test';
import { LANGS, text, useLang, type Lang } from './support';
import {
  archiveAsset, changeStatus, createAsset, createCategory, createViewer, hostile, hostileScript, JEDDAH, offset, RIYADH,
  unique, watchForScripts,
} from './fixtures';

const mapOf = (page: import('@playwright/test').Page, lang: Lang) => page.getByRole('region', { name: text(lang, 'map') });

test('TC033_status_change_shows_in_the_list_and_in_the_map_points', async ({ page }) => {
  await useLang(page, 'en');
  const category = await createCategory(page);
  const asset = await createAsset(page, category.id, unique('Pump'), RIYADH, { status: 'GOOD' });

  await page.goto(`/assets?categoryIds=${category.id}`);
  await expect(page.getByRole('row').filter({ hasText: asset.name })).toContainText(text('en', 'GOOD'));
  await page.goto(`/map?categoryIds=${category.id}`);
  await expect(mapOf(page, 'en')).toHaveAttribute('data-ready', 'true');
  await expect(mapOf(page, 'en').locator('.mk.GOOD')).toHaveCount(1);

  await changeStatus(page, asset, category.id, 'NEEDS_MAINTENANCE');

  await page.goto(`/assets?categoryIds=${category.id}`);
  const row = page.getByRole('row').filter({ hasText: asset.name });
  await expect(row).toContainText(text('en', 'MAINT'));
  await expect(row).not.toContainText(text('en', 'GOOD'));
  await page.goto(`/map?categoryIds=${category.id}`);
  await expect(mapOf(page, 'en')).toHaveAttribute('data-ready', 'true');
  await expect(mapOf(page, 'en').locator('.mk.MAINT')).toHaveCount(1);
  await expect(mapOf(page, 'en').locator('.mk.GOOD')).toHaveCount(0);
});

test('TC046_an_archived_asset_is_gone_from_list_map_search_and_dashboard', async ({ page }) => {
  await useLang(page, 'en');
  const category = await createCategory(page);
  const token = unique('Gone');
  const asset = await createAsset(page, category.id, token, RIYADH);

  // Before: the asset is on every surface.
  const found = page.getByRole('row').filter({ hasText: token });
  await page.goto(`/assets?categoryIds=${category.id}`);
  await expect(found).toHaveCount(1);
  await page.goto(`/assets?categoryIds=${category.id}&q=${encodeURIComponent(token)}`);
  await expect(found).toHaveCount(1);
  await page.goto(`/map?categoryIds=${category.id}`);
  await expect(mapOf(page, 'en')).toHaveAttribute('data-ready', 'true');
  await expect(page.getByText('1 result')).toBeVisible();
  await page.goto('/');
  const dashboardRow = page.getByRole('list', { name: text('en', 'byCat') }).getByRole('listitem').filter({ hasText: category.nameEn });
  await expect(dashboardRow.locator('b')).toHaveText('1');

  await archiveAsset(page, asset);

  // After: gone from the list, the search, the map and the dashboard count.
  await page.goto(`/assets?categoryIds=${category.id}`);
  await expect(page.getByText(text('en', 'noResults'))).toBeVisible();
  await expect(found).toHaveCount(0);
  await page.goto(`/assets?categoryIds=${category.id}&q=${encodeURIComponent(token)}`);
  await expect(page.getByText(text('en', 'noResults'))).toBeVisible();
  await expect(found).toHaveCount(0);
  await page.goto(`/map?categoryIds=${category.id}`);
  await expect(page.getByText('0 results')).toBeVisible();
  await expect(mapOf(page, 'en').locator('.mk')).toHaveCount(0);
  await page.goto('/');
  await expect(dashboardRow.locator('b')).toHaveText('0');
});

for (const lang of LANGS) {
  test(`TC065_markup_is_text_in_the_lists_the_dashboard_and_the_users_screen_${lang}`, async ({ page }) => {
    await useLang(page, lang);
    const noScript = watchForScripts(page);
    const tag = unique('t17');
    const category = await createCategory(page, { nameAr: hostileScript(`${tag} ع`), nameEn: hostile(`${tag} en`) });
    const name = hostile(`${tag} asset`);
    await createAsset(page, category.id, name, RIYADH, { notes: hostileScript('notes') });
    const user = await createViewer(page, hostile(`${tag} user`));

    await page.goto(`/assets?categoryIds=${category.id}`);
    const row = page.getByRole('row').filter({ hasText: name });
    await expect(row).toHaveCount(1);
    await expect(row).toContainText(lang === 'en' ? category.nameEn : category.nameAr);
    await noScript();

    await page.goto('/');
    await expect(page.getByRole('list', { name: text(lang, 'byCat') }).getByText(lang === 'en' ? category.nameEn : category.nameAr)).toBeVisible();
    await noScript();

    await page.goto('/categories');
    await expect(page.getByRole('main').getByText(lang === 'en' ? category.nameEn : category.nameAr).first()).toBeVisible();
    await noScript();

    await page.goto('/users');
    await expect(page.getByRole('main').getByText(user.fullName)).toBeVisible();
    await noScript();
  });

  test(`TC065_markup_is_text_in_the_map_popup_and_the_cluster_label_${lang}`, async ({ page }) => {
    await useLang(page, lang);
    const noScript = watchForScripts(page);
    const tag = unique('t17');
    const category = await createCategory(page, { nameAr: hostileScript(`${tag} ع`), nameEn: hostile(`${tag} en`) });
    // Two assets 4 m apart form one cluster; the third, in Jeddah, stays a single marker with a popup.
    await createAsset(page, category.id, hostile(`${tag} near 1`), RIYADH);
    await createAsset(page, category.id, hostile(`${tag} near 2`), offset(4));
    const single = hostile(`${tag} single`);
    await createAsset(page, category.id, single, JEDDAH);

    await page.goto(`/map?categoryIds=${category.id}`);
    const map = mapOf(page, lang);
    await expect(map).toHaveAttribute('data-ready', 'true');

    const cluster = map.locator('.cl');
    await expect(cluster).toHaveCount(1);
    await expect(cluster.locator('.sr-only')).toContainText(text(lang, 'assets')); // static label + a number, never asset data
    expect(await cluster.innerHTML()).not.toContain('<img');
    await noScript();

    // Selecting the asset's card in the column opens its popup on the map (task-specs T-13); a click on the marker itself
    // is TC-052. This avoids a click on a marker that is still settling after the clustered first draw.
    await page.locator('.rcard').filter({ hasText: single }).click();
    const popup = page.locator('.leaflet-popup-content');
    await expect(popup.getByText(single)).toBeVisible();
    await expect(popup.getByText(lang === 'en' ? category.nameEn : category.nameAr)).toBeVisible();
    await noScript();
  });

  test(`TC065_markup_is_text_in_the_proximity_panel_${lang}`, async ({ page }) => {
    await useLang(page, lang);
    const noScript = watchForScripts(page);
    const tag = unique('t17');
    const category = await createCategory(page);
    const neighbourName = hostile(`${tag} neighbour`);
    await createAsset(page, category.id, neighbourName, offset(4), { notes: hostileScript('notes') });
    const subject = await createAsset(page, category.id, unique('Subject'), RIYADH);

    // The same-category check of this asset's category, by URL and parameters: another nearby request can answer first.
    const answered = page.waitForResponse((r) => r.url().includes('/api/assets/nearby') && new URL(r.url()).searchParams.get('categoryId') === String(category.id) && r.status() === 200);
    await page.goto(`/assets/${subject.id}/edit`);
    await answered;
    const panel = page.locator('.prox');
    await expect(panel).toContainText(neighbourName);
    await noScript();
  });
}
