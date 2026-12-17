// TC-081 (part: harness and the shell screens): each shell screen (AR/EN, 1366/390 px, light) is compared with
// the G2 prototype (v1.4.4) screen. In T-03 only the shell is compared (Q7, D-46): the header and, on mobile,
// the tab bar are captured as elements (the body is hidden), so the threshold maxDiffPixelRatio 0.02 applies to
// the shell itself, not to an almost empty page. Differences above it fail and are listed in the report.
// Baselines: BASELINE=prototype npx playwright test --project=visual --update-snapshots=all
import { expect, test } from '@playwright/test';
import { LANGS, openApp, openPrototype, SHELL_SCREENS, WIDTHS } from './support';

const fromPrototype = process.env.BASELINE === 'prototype';

for (const screen of SHELL_SCREENS) {
  for (const lang of LANGS) {
    for (const size of WIDTHS) {
      const name = `${screen.id}-${lang}-${size.name}`;
      test(`TC081_shell_${screen.id}_${lang}_${size.name}_matches_the_prototype`, async ({ page }) => {
        await page.setViewportSize({ width: size.width, height: size.height });
        if (fromPrototype) await openPrototype(page, screen.prototype, lang);
        else await openApp(page, screen.app, lang);
        await expect(page.locator('header.top')).toHaveScreenshot(`${name}-header.png`);
        if (size.width < 821) await expect(page.locator('nav.tabbar')).toHaveScreenshot(`${name}-tabbar.png`);
      });
    }
  }
}
