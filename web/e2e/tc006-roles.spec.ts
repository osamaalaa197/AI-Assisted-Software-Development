// TC-006: a Viewer sees no Add, Categories or Users entries, on desktop (header) and mobile (tab bar); an
// admin-only page opened directly shows the 403 page in place with a way home (T-05 Q3). UI only: GET /auth/me
// is answered with a Viewer in the browser (T-05 Q1 — no Viewer can be created before T-07); the server's own
// enforcement is TC-007 / TC-076. Edit and delete buttons do not exist yet: T-09 / T-11 extend this check.
import { expect, test } from '@playwright/test';
import { expectNoAxeViolations, fakeSession, LANGS, text, useLang } from './support';

const VIEWER = { id: 99, fullName: 'Viewer E2E', username: 'viewer.e2e', role: 'VIEWER' };
const ADMIN_ONLY = ['/assets/new', '/assets/7/edit', '/categories', '/users'];

for (const lang of LANGS) {
  test(`TC006_viewer_navigation_has_no_admin_entries_${lang}`, async ({ page }) => {
    await fakeSession(page, VIEWER);
    await useLang(page, lang);
    await page.goto('/');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(text(lang, 'dashboard'));

    const header = page.locator('header.top');
    await expect(header.locator('nav.main a')).toHaveText([text(lang, 'dashboard'), text(lang, 'assets')]);
    for (const key of ['add', 'categories', 'users']) await expect(page.getByRole('link', { name: text(lang, key) })).toHaveCount(0);
    await expectNoAxeViolations(page);

    await page.setViewportSize({ width: 390, height: 844 });
    await expect(page.locator('nav.tabbar a')).toHaveText([text(lang, 'dashboard'), text(lang, 'assets')]);
    await expect(page.locator('nav.tabbar .fab')).toHaveCount(0);
    await expectNoAxeViolations(page);
  });
}

test('TC006_viewer_opening_an_admin_page_sees_the_403_page_in_place', async ({ page }) => {
  await fakeSession(page, VIEWER);
  await useLang(page, 'ar');
  for (const path of ADMIN_ONLY) {
    await page.goto(path);
    await expect(page.getByText(text('ar', 'forbidden')), path).toBeVisible();
    await expect(page).toHaveURL(new RegExp(`${path.replaceAll('/', '\\/')}$`));
    await expect(page).toHaveTitle(`${text('ar', 'forbidden')} · ${text('ar', 'app')}`);
    await expect(page.getByRole('link', { name: text('ar', 'home') })).toHaveAttribute('href', '/');
    await expectNoAxeViolations(page);
  }
});

test('TC006_admin_sees_every_entry', async ({ page }) => {
  await page.goto('/'); // the real E2E admin session (auth.setup.ts)
  await expect(page.locator('header.top nav.main a')).toHaveText(['dashboard', 'assets', 'categories', 'users'].map((k) => text('ar', k)));
  // The header's own Add link; the dashboard's empty-state action has the same name (T-14, D-58), so scope to the header.
  await expect(page.locator('header.top').getByRole('link', { name: text('ar', 'add') })).toBeVisible();
  await page.goto('/users');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('ar', 'users'));
});
