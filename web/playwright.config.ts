// E2E (task-specs T-03, test-strategy): Playwright + axe on Chromium and WebKit.
// CI: against the compose stack (compose.yaml + compose.e2e.yaml) on https://localhost:8443 with the mkcert CA
// trusted; never the real tile servers (ADR-006). E2E_BASE_URL overrides it (local runs: `vite preview`).
// TC-081 visual conformance runs in Chromium only, against the G2 prototype baselines in src/test/visual/baseline/.
import { defineConfig, devices } from '@playwright/test';

const baseURL = process.env.E2E_BASE_URL ?? 'https://localhost:8443';

export default defineConfig({
  testDir: 'e2e',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }], ['junit', { outputFile: 'test-results/junit.xml' }]] : 'list',
  snapshotPathTemplate: 'src/test/visual/baseline/{arg}{ext}',
  expect: {
    // Q7 (D-48): differences above 2 % of the pixels fail and are listed in the report.
    toHaveScreenshot: { maxDiffPixelRatio: 0.02, animations: 'disabled', caret: 'hide', scale: 'css' },
  },
  use: {
    baseURL,
    trace: 'retain-on-failure',
    locale: 'en-US',
    timezoneId: 'Asia/Riyadh',
    // Local runs without mkcert only (a self-signed certificate); CI never sets it and trusts the mkcert CA.
    ignoreHTTPSErrors: process.env.E2E_INSECURE_LOCAL === '1',
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'], viewport: { width: 1366, height: 768 } }, testIgnore: /tc081-visual/ },
    { name: 'webkit', use: { ...devices['Desktop Safari'], viewport: { width: 1366, height: 768 } }, testIgnore: /tc081-visual/ },
    { name: 'visual', use: { ...devices['Desktop Chrome'], viewport: { width: 1366, height: 768 } }, testMatch: /tc081-visual/ },
  ],
});
