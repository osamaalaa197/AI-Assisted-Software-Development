// SCR-09 Categories on the real stack (T-06 part 3). TC-024 (E2E check of the task): an unused category is
// deleted and disappears. TC-020 (E part): added with both names; a blank name shows REQUIRED under its field.
// TC-021/TC-022 through the screen: a duplicate English name in another case is refused under that field; a
// rename shows at once. axe is clean on the page and in each dialog, in Arabic and English, and the page has no
// horizontal overflow at 390 px (RV-AR-31). Names are unique per run: the database is shared by every test.
import { expect, test, type Page } from '@playwright/test';
import { expectNoAxeViolations, LANGS, strings, text, useLang, waitForDialogSettled } from './support';

const errors = strings.en.errors as Record<string, Record<string, string> | string>;
const unique = (prefix: string) => `${prefix} ${Math.random().toString(36).slice(2, 10)}`;

async function addCategory(page: Page, nameAr: string, nameEn: string) {
  await page.getByRole('button', { name: text('en', 'addCat') }).click();
  const dialog = page.getByRole('dialog', { name: text('en', 'addCat') });
  await dialog.getByRole('textbox', { name: text('en', 'nameAr') }).fill(nameAr);
  await dialog.getByRole('textbox', { name: text('en', 'nameEn') }).fill(nameEn);
  await dialog.getByRole('button', { name: text('en', 'saveC') }).click();
  return dialog;
}

test.beforeEach(async ({ page }) => {
  await useLang(page, 'en');
  await page.goto('/categories');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('en', 'categories'));
  await expect(page.getByRole('row').nth(1)).toBeVisible(); // the list has loaded
});

test('TC024_delete_an_unused_category_removes_it', async ({ page }) => {
  const nameAr = unique('تصنيف للحذف');
  const nameEn = unique('To delete');
  await expect(await addCategory(page, nameAr, nameEn)).toBeHidden();
  const row = page.getByRole('row').filter({ hasText: nameEn });
  await expect(row).toHaveCount(1);

  await row.getByRole('button', { name: `${text('en', 'del')}: ${nameEn}` }).click();
  const dialog = page.getByRole('dialog', { name: text('en', 'delCatQ') });
  await expect(dialog.getByText(nameEn)).toBeVisible();
  await waitForDialogSettled(dialog); // 0.2 s fade-in: axe would read a blended colour
  await expectNoAxeViolations(page);
  await page.keyboard.press('Enter'); // focus is on Delete: Enter = confirm (ui-spec §13)

  await expect(dialog).toBeHidden();
  await expect(page.getByRole('row').filter({ hasText: nameEn })).toHaveCount(0);
  await page.reload();
  await expect(page.getByRole('row').nth(1)).toBeVisible();
  await expect(page.getByRole('row').filter({ hasText: nameEn })).toHaveCount(0);
});

test('TC020_add_with_both_names_and_a_blank_name_is_required', async ({ page }) => {
  const dialog = await addCategory(page, unique('اسم'), '   ');
  const nameEn = dialog.getByRole('textbox', { name: text('en', 'nameEn') });
  await expect(nameEn).toHaveAttribute('aria-invalid', 'true');
  await expect(nameEn).toHaveAccessibleDescription((errors.REQUIRED as Record<string, string>).general!);
  await expect(nameEn).toBeFocused();
  await waitForDialogSettled(dialog);
  await expectNoAxeViolations(page); // dialog with an error shown

  const english = unique('Added');
  await nameEn.fill(english);
  await nameEn.press('Enter');
  await expect(dialog).toBeHidden();
  await expect(page.getByRole('status')).toHaveText(text('en', 'catSaved'));
  await expect(page.getByRole('row').filter({ hasText: english })).toHaveCount(1);
});

test('TC021_TC022_duplicate_in_another_case_is_refused_and_a_rename_shows_at_once', async ({ page }) => {
  const english = unique('Meters');
  await expect(await addCategory(page, unique('عدادات'), english)).toBeHidden();

  const dialog = await addCategory(page, unique('عدادات اخرى'), english.toUpperCase());
  const nameEn = dialog.getByRole('textbox', { name: text('en', 'nameEn') });
  await expect(nameEn).toHaveAccessibleDescription(errors.CATEGORY_NAME_TAKEN as string);
  await dialog.getByRole('button', { name: text('en', 'cancel') }).click();
  await expect(dialog).toBeHidden();

  const renamed = unique('Water meters');
  await page.getByRole('button', { name: `${text('en', 'edit')}: ${english}` }).click();
  const edit = page.getByRole('dialog', { name: text('en', 'editCat') });
  await edit.getByRole('textbox', { name: text('en', 'nameEn') }).fill(renamed);
  await edit.getByRole('button', { name: text('en', 'saveC') }).click();
  await expect(edit).toBeHidden();
  await expect(page.getByRole('row').filter({ hasText: renamed })).toHaveCount(1);
  await expect(page.getByRole('button', { name: `${text('en', 'edit')}: ${renamed}` })).toBeFocused(); // RV-AR-02
});

for (const lang of LANGS) {
  test(`TC024_categories_page_passes_axe_and_fits_390px_${lang}`, async ({ page }) => {
    await useLang(page, lang);
    await page.goto('/categories');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(text(lang, 'categories'));
    await expect(page.getByRole('row').nth(1)).toBeVisible();
    await expectNoAxeViolations(page);
    await page.getByRole('button', { name: text(lang, 'addCat') }).click();
    await waitForDialogSettled(page.getByRole('dialog')); // visible and its fade-in finished
    await expectNoAxeViolations(page);
    await page.keyboard.press('Escape');
    await expect(page.getByRole('dialog')).toBeHidden();

    await page.setViewportSize({ width: 390, height: 844 });
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow, 'horizontal overflow at 390 px').toBeLessThanOrEqual(0);
    await expectNoAxeViolations(page);
  });
}
