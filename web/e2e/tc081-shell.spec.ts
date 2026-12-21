// TC-081 (part: the shell screens): every route renders in AR and EN at 1366 and 390 px with a clean axe check,
// no horizontal overflow at 390 px (RV-AR-31) and shell targets of at least 44 px on mobile (RV-AR-10).
import { expect, test } from '@playwright/test';
import { expectNoAxeViolations, LANGS, text, useLang, watchCspViolations, WIDTHS } from './support';

test.describe.configure({ timeout: 120_000 }); // 11 routes with an axe run each

const ROUTES = ['/', '/map', '/assets', '/assets/new', '/assets/7/edit', '/assets/7', '/categories', '/users', '/403', '/no-such-page', '/login'];

for (const lang of LANGS) {
  for (const size of WIDTHS) {
    test(`TC081_shell_routes_render_and_pass_axe_${lang}_${size.name}`, async ({ page }) => {
      await useLang(page, lang);
      const csp = watchCspViolations(page); // fonts, styles, scripts, images: no screen may be refused by the CSP (ADR-006)
      await page.setViewportSize({ width: size.width, height: size.height });
      for (const route of ROUTES) {
        await page.goto(route);
        await expect(page.locator('main').first(), route).toBeVisible();
        await expect(page).toHaveTitle(new RegExp(` · ${text(lang, 'app')}$`));
        await page.evaluate(() => document.fonts.ready);
        await expectNoAxeViolations(page);
        expect(csp, `${route}: CSP violations`).toEqual([]);
        if (size.width === 390) {
          const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
          expect(overflow, `${route}: horizontal overflow at 390 px`).toBeLessThanOrEqual(0);
        }
      }
    });
  }
}

test('TC081_shell_targets_are_at_least_44px_on_mobile', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto('/');
  await page.locator('h1').waitFor(); // the shell renders once the session check has answered (T-05)
  const targets = page.locator('header.top a:visible, header.top button:visible, nav.tabbar a:visible');
  const count = await targets.count();
  expect(count).toBeGreaterThan(5);
  for (let i = 0; i < count; i++) {
    const box = (await targets.nth(i).boundingBox())!;
    const label = await targets.nth(i).evaluate((el) => el.getAttribute('aria-label') ?? el.textContent);
    if (await targets.nth(i).evaluate((el) => el.classList.contains('brand'))) continue; // the logo link, as the prototype
    expect(Math.min(box.width, box.height), `${label}`).toBeGreaterThanOrEqual(44);
  }
});
