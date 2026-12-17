// TC-063: first visit Arabic RTL; switch to English LTR, all labels translated; the choice persists after reload.
// TC-064 (E part in the shell): the user's own name is isolated (<bdi>) in both directions.
import { expect, test } from '@playwright/test';
import { expectNoAxeViolations, text } from './support';

test('TC063_first_visit_Arabic_RTL_switch_to_English_LTR_persists_after_reload', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('html')).toHaveAttribute('lang', 'ar');
  await expect(page.locator('html')).toHaveAttribute('dir', 'rtl');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('ar', 'dashboard'));
  await expectNoAxeViolations(page);

  await page.getByRole('button', { name: text('ar', 'lang') }).click();
  await expect(page.locator('html')).toHaveAttribute('lang', 'en');
  await expect(page.locator('html')).toHaveAttribute('dir', 'ltr');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('en', 'dashboard'));
  const nav = page.getByRole('navigation', { name: text('en', 'mainNav') }).first();
  for (const key of ['dashboard', 'assets', 'categories', 'users']) await expect(nav).toContainText(text('en', key));
  await expect(page).toHaveTitle(`${text('en', 'dashboard')} · ${text('en', 'app')}`);
  await expectNoAxeViolations(page);

  await page.reload();
  await expect(page.locator('html')).toHaveAttribute('dir', 'ltr');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('en', 'dashboard'));

  await page.getByRole('button', { name: text('en', 'lang') }).click();
  await page.reload();
  await expect(page.locator('html')).toHaveAttribute('dir', 'rtl');
});

test('TC064_user_name_is_isolated_in_both_directions', async ({ page }) => {
  await page.goto('/');
  for (const lang of ['ar', 'en'] as const) {
    const name = page.locator('header .who bdi');
    await expect(name).toHaveCount(1);
    expect(await name.evaluate((el) => getComputedStyle(el).unicodeBidi)).toBe('isolate');
    if (lang === 'ar') await page.getByRole('button', { name: text('ar', 'lang') }).click();
  }
});
