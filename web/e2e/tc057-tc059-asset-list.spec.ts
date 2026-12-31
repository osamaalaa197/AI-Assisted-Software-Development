// SCR-04 Assets list on the real stack (T-12 part 2). TC-057 (E part): category + status + text narrow the list, the
// filters are in the URL, dates typed in other forms are accepted and a date that does not exist is refused under
// its field; TC-059 (E part): 20 per page, newest first, «Page 1 of 2». The test creates its own category and assets
// through the API (unique names; the database is shared by every test and seed rows may be deleted by TC-076).
import { expect, test, type Page } from '@playwright/test';
import { expectNoAxeViolations, strings, text, useLang, waitForDialogSettled } from './support';

const errors = strings.en.errors as Record<string, Record<string, string> | string>;
const unique = (prefix: string) => `${prefix} ${Math.random().toString(36).slice(2, 10)}`;

async function xsrf(page: Page) {
  await page.request.get('/api/auth/antiforgery');
  const cookie = (await page.context().cookies()).find((c) => c.name === 'XSRF-TOKEN');
  return decodeURIComponent(cookie?.value ?? '');
}

async function createCategory(page: Page) {
  const response = await page.request.post('/api/categories', {
    data: { nameAr: unique('تصنيف بحث'), nameEn: unique('Search cat') },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status()).toBe(201);
  return (await response.json()) as { id: number; nameEn: string };
}

async function createAsset(page: Page, categoryId: number, name: string, status: string) {
  const response = await page.request.post('/api/assets', {
    multipart: { name, categoryId: String(categoryId), status, lat: '24.7136', lng: '46.6753' },
    headers: { 'X-XSRF-TOKEN': await xsrf(page) },
  });
  expect(response.status(), `create ${name}`).toBe(201);
}

test('TC057_category_status_and_text_combine_and_live_in_the_url', async ({ page }) => {
  await useLang(page, 'en');
  const category = await createCategory(page);
  const token = unique('Pump');
  await createAsset(page, category.id, `${token} A`, 'GOOD');
  await createAsset(page, category.id, `${token} B`, 'OUT_OF_SERVICE');

  await page.goto(`/assets?categoryIds=${category.id}`);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('en', 'assets'));
  const rows = page.getByRole('row');
  await expect(rows.filter({ hasText: token })).toHaveCount(2);

  await page.getByRole('searchbox', { name: text('en', 'search') }).fill(`${token} B`);
  await expect(rows.filter({ hasText: token })).toHaveCount(1);
  await expect(page).toHaveURL(new RegExp(`q=${encodeURIComponent(`${token} B`).replace(/%20/g, '(\\+|%20)')}`));

  await page.getByRole('searchbox', { name: text('en', 'search') }).fill(token);
  await page.getByRole('group', { name: text('en', 'status') }).getByRole('button', { name: text('en', 'GOOD') }).click();
  await expect(rows.filter({ hasText: token })).toHaveCount(1);
  await expect(rows.filter({ hasText: `${token} A` })).toHaveCount(1);
  await expect(page).toHaveURL(/statuses=GOOD/);

  await page.reload(); // the URL alone restores the screen
  await expect(rows.filter({ hasText: `${token} A` })).toHaveCount(1);
  await expectNoAxeViolations(page);
});

test('TC057_dates_typed_in_other_forms_are_accepted_and_a_missing_day_is_refused', async ({ page }) => {
  await useLang(page, 'en');
  const category = await createCategory(page);
  const name = unique('Dated');
  await createAsset(page, category.id, name, 'GOOD');
  const today = new Intl.DateTimeFormat('en-GB', { timeZone: 'Asia/Riyadh', day: '2-digit', month: '2-digit', year: 'numeric' })
    .format(new Date()).split('/');
  const [dd, mm, yyyy] = today as [string, string, string];

  await page.goto(`/assets?categoryIds=${category.id}`);
  await page.getByRole('button', { name: text('en', 'regRange') }).click();
  const from = page.getByLabel(text('en', 'from'), { exact: true });
  const to = page.getByLabel(text('en', 'to'), { exact: true });

  await from.fill('31/02/2026');
  await from.press('Enter');
  await expect(from).toHaveAttribute('aria-invalid', 'true');
  await expect(from).toHaveAccessibleDescription('Enter the date as DD/MM/YYYY');

  await from.fill(`${dd}${mm}${yyyy}`); // DDMMYYYY, today in Riyadh
  await from.press('Enter');
  await expect(page).toHaveURL(new RegExp(`from=${yyyy}-${mm}-${dd}`)); // the from date is applied before "to" is typed
  await to.fill(`${Number(dd)}.${Number(mm)}.${yyyy}`); // D.M.YYYY
  await to.press('Enter');
  await expect(page).toHaveURL(new RegExp(`from=${yyyy}-${mm}-${dd}&to=${yyyy}-${mm}-${dd}`));
  await expect(page.getByRole('row').filter({ hasText: name })).toHaveCount(1);

  await from.fill(`${Number(dd) === 28 ? '01' : '28'}/${mm}/${Number(yyyy) + 1}`); // after the end date
  await from.press('Enter');
  await expect(from).toHaveAccessibleDescription((errors.INVALID_VALUE as Record<string, string>).dateRange!);
  await expect(page).toHaveURL(new RegExp(`from=${yyyy}-${mm}-${dd}`)); // nothing applied
});

test('TC059_twenty_per_page_newest_first', async ({ page }) => {
  await useLang(page, 'en');
  const category = await createCategory(page);
  const token = unique('Page');
  for (let i = 1; i <= 21; i += 1) await createAsset(page, category.id, `${token} ${String(i).padStart(2, '0')}`, 'GOOD');

  await page.goto(`/assets?categoryIds=${category.id}`);
  const rows = page.getByRole('row').filter({ hasText: token });
  await expect(rows).toHaveCount(20);
  await expect(rows.first()).toContainText(`${token} 21`); // newest registration first
  await expect(page.getByText(`${text('en', 'page')} 1 ${text('en', 'of')} 2`)).toBeVisible();

  await page.getByRole('button', { name: text('en', 'next') }).click();
  await expect(page).toHaveURL(/page=2/);
  await expect(rows).toHaveCount(1);
  await expect(rows.first()).toContainText(`${token} 01`);
  await expect(page.getByRole('button', { name: text('en', 'next') })).toBeDisabled();
  await expect(page.getByRole('button', { name: text('en', 'prev') })).toBeFocused(); // focus kept on a live control
});

test.describe('phone', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('TC057_filter_sheet_traps_focus_applies_on_close_and_the_page_does_not_overflow', async ({ page }) => {
    await useLang(page, 'ar');
    const category = await createCategory(page);
    await createAsset(page, category.id, unique('Sheet'), 'NEEDS_MAINTENANCE');
    await page.goto(`/assets?categoryIds=${category.id}`);
    await expect(page.locator('.rcard').first()).toBeVisible();

    const opener = page.getByRole('button', { name: new RegExp(`^${text('ar', 'filters')}`) }); // the name carries the active-filter count
    await opener.click();
    const sheet = page.getByRole('dialog', { name: text('ar', 'filters'), exact: true });
    await waitForDialogSettled(sheet); // the sheet has no animation today; the helper keeps axe safe if one is added
    await expectNoAxeViolations(page);
    await sheet.getByRole('button', { name: text('ar', 'OUT') }).click();
    await page.keyboard.press('Escape');
    await expect(sheet).toBeHidden();
    await expect(opener).toBeFocused();
    await expect(page).toHaveURL(/statuses=OUT_OF_SERVICE/);
    await expect(page.getByText(text('ar', 'noResults'))).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  });
});
