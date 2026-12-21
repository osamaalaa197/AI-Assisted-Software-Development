// T-07 part 2 — SCR-10 / SCR-11 end to end (T-07 Q8): TC-011 (E: an admin adds a user in the dialog, the user signs
// in), TC-016 (E: on your own row Deactivate and Role are disabled), plus axe on the screen and the open dialog, no
// horizontal overflow at 390 px (RV-AR-31) and focus back on the row's button after closing a dialog.
import { expect, test } from '@playwright/test';
import { ADMIN, expectNoAxeViolations, SIGNED_OUT, text } from './support';

const ar = (key: string) => text('ar', key);
const unique = () => `e2e.${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}`;

test('TC011_admin_adds_a_user_in_the_dialog_and_the_new_user_can_sign_in', async ({ page, browser }) => {
  const username = unique();
  const fullName = `مستخدم ${username}`;
  await page.goto('/users');
  await page.getByRole('button', { name: ar('addUser') }).click();
  const dialog = page.getByRole('dialog', { name: ar('addUser') });
  await expect(dialog.getByLabel(ar('fullName'))).toBeFocused();
  await dialog.getByLabel(ar('fullName')).fill(fullName);
  await dialog.getByLabel(ar('username')).fill(username);
  await dialog.getByLabel(ar('password')).fill('1234567');
  await dialog.getByLabel(ar('password')).press('Enter');
  await expect(dialog.getByLabel(ar('password'))).toHaveAttribute('aria-invalid', 'true'); // 7 characters: refused
  await dialog.getByLabel(ar('password')).fill('e2e-pass-123');
  await dialog.getByLabel(ar('password')).press('Enter');

  await expect(dialog).toBeHidden();
  await expect(page.getByRole('main').getByText(fullName)).toBeVisible();

  const fresh = await browser.newContext({ storageState: SIGNED_OUT });
  const other = await fresh.newPage();
  await other.goto('/login');
  await other.getByLabel(ar('username')).fill(username.toUpperCase()); // any letter case (C-02)
  await other.getByLabel(ar('password')).fill('e2e-pass-123');
  await other.getByRole('button', { name: ar('signin'), exact: true }).click();
  await expect(other.getByRole('heading', { level: 1 })).toHaveText(ar('dashboard'));
  await expect(other.getByRole('link', { name: ar('users') })).toHaveCount(0); // a Viewer
  await fresh.close();
});

test('TC016_on_your_own_row_deactivate_and_role_are_disabled', async ({ page }) => {
  await page.goto('/users');
  const ownName = ADMIN.username; // the first admin's full name is its username (T-02 Q3)
  const deactivate = page.getByRole('button', { name: `${ar('deactivate')}: ${ownName}`, exact: true });
  await expect(deactivate).toBeDisabled();

  const edit = page.getByRole('button', { name: `${ar('edit')}: ${ownName}`, exact: true });
  await edit.click();
  const dialog = page.getByRole('dialog', { name: ar('editUser') });
  await expect(dialog.getByRole('combobox', { name: ar('role') })).toBeDisabled();
  // The dialog fades in over 0.2 s (dialog.css, dlg-pop). Until the fade ends the text colour is a blend with the
  // background, so axe would read a colour the page does not use. Wait for the finite animations on the dialog only.
  await dialog.evaluate(async (el) => {
    await Promise.all(
      el.getAnimations({ subtree: true })
        .filter((a) => a.effect?.getComputedTiming().iterations !== Infinity)
        .map((a) => a.finished),
    );
  });
  await expectNoAxeViolations(page);
  await dialog.getByRole('button', { name: ar('cancel') }).click();
  await expect(dialog).toBeHidden();
  await expect(edit).toBeFocused(); // RV-AR-02: focus back to the row's button
});

test('TC016_users_screen_passes_axe_and_has_no_horizontal_overflow_at_390_px', async ({ page }) => {
  await page.goto('/users');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(ar('users'));
  await expect(page.getByRole('main').getByRole('row').nth(1)).toBeVisible();
  await expectNoAxeViolations(page);

  await page.setViewportSize({ width: 390, height: 844 });
  await expect(page.getByRole('button', { name: `${ar('edit')}: ${ADMIN.username}`, exact: true })).toBeVisible();
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
  expect(overflow).toBeLessThanOrEqual(0);
  await expectNoAxeViolations(page);
});
