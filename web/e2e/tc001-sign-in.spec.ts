// TC-001 (E part; the API part is T-04): an active user types the username in another letter case with the right
// password → signed in, lands on the dashboard. A wrong sign-in shows the approved message and stays on sign-in.
// The sign-in screen passes axe in both languages, without horizontal overflow at 390 px (RV-AR-31).
import { expect, test } from '@playwright/test';
import { ADMIN, expectNoAxeViolations, LANGS, SIGNED_OUT, strings, text, useLang } from './support';

test.use({ storageState: SIGNED_OUT });

test('TC001_username_in_another_letter_case_signs_in_and_lands_on_the_dashboard', async ({ page }) => {
  await page.goto('/');
  await expect(page).toHaveURL(/\/login$/);
  await page.getByLabel(text('ar', 'username')).fill(ADMIN.username.toUpperCase());
  await page.getByLabel(text('ar', 'password')).fill(ADMIN.password);
  await page.getByRole('button', { name: text('ar', 'signin'), exact: true }).click();

  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('ar', 'dashboard'));
  await expect(page).toHaveURL(/\/$/);
  await expect(page.locator('header .who bdi')).toHaveText(ADMIN.username); // full name = username (T-02 Q3)
});

test('TC001_wrong_credentials_show_the_approved_message_and_stay_on_sign_in', async ({ page }) => {
  await page.goto('/login');
  // A fresh unknown username each run: the failure counter is per username + client (ADR-007), so reruns never 429.
  await page.getByLabel(text('ar', 'username')).fill(`nobody-${Date.now()}`);
  await page.getByLabel(text('ar', 'password')).fill('not-the-password');
  await page.getByRole('button', { name: text('ar', 'signin'), exact: true }).click();

  const errors = strings.ar.errors as Record<string, string>;
  await expect(page.getByRole('alert')).toHaveText(errors.INVALID_CREDENTIALS!);
  await expect(page).toHaveURL(/\/login$/);
  await expectNoAxeViolations(page); // with the error shown
});

for (const lang of LANGS) {
  test(`TC001_sign_in_screen_passes_axe_and_fits_390px_${lang}`, async ({ page }) => {
    await useLang(page, lang);
    await page.goto('/login');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(text(lang, 'signin'));
    await expect(page).toHaveTitle(`${text(lang, 'signin')} · ${text(lang, 'app')}`);
    await expect(page.locator('html')).toHaveAttribute('dir', lang === 'ar' ? 'rtl' : 'ltr');
    await expectNoAxeViolations(page);
    await page.setViewportSize({ width: 390, height: 844 });
    await expectNoAxeViolations(page);
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(0);
  });
}
