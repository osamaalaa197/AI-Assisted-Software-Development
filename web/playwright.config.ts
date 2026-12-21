// E2E (task-specs T-03, test-strategy): Playwright + axe on Chromium and WebKit.
// CI: against the compose stack (compose.yaml + compose.e2e.yaml) on https://localhost:8443 with the mkcert CA
// trusted; never the real tile servers (ADR-006). E2E_BASE_URL overrides it (local runs: `vite preview`).
// TC-081 visual conformance runs in Chromium only, against the G2 prototype baselines in src/test/visual/baseline/.
// Sessions (T-05 Q2): the "setup" project signs in once as the E2E admin (E2E_ADMIN_USERNAME / E2E_ADMIN_PASSWORD,
// the first admin of the run's .env) and Chromium/WebKit reuse it; the visual project fakes GET /api/auth/me.
import { defineConfig, devices } from '@playwright/test';

const baseURL = process.env.E2E_BASE_URL ?? 'https://localhost:8443';
const ADMIN_STATE = 'e2e/.auth/admin.json'; // written by e2e/auth.setup.ts (same path as ADMIN_STATE in e2e/support.ts)

// Browsers of the main suite (chromium, webkit: the e2e job) and of the T-17 regression job: the branded Chrome and Edge
// channels and Firefox (TC-072). Every project reads the same admin session and runs at 1366 x 768 unless the test sets a viewport.
const BROWSERS = [
  { name: 'chromium', device: devices['Desktop Chrome'] },
  { name: 'webkit', device: devices['Desktop Safari'] },
  { name: 'chrome', device: { ...devices['Desktop Chrome'], channel: 'chrome' } },
  { name: 'msedge', device: { ...devices['Desktop Edge'], channel: 'msedge' } },
  // Firefox keeps its own store: it is told to trust the system roots, where the CI mkcert CA is installed (no ignoreHTTPSErrors).
  { name: 'firefox', device: { ...devices['Desktop Firefox'], launchOptions: { firefoxUserPrefs: { 'security.enterprise_roots.enabled': true } } } },
];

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
    { name: 'setup', testMatch: /auth\.setup\.ts/ },
    ...BROWSERS.flatMap((browser) => [
      {
        name: browser.name,
        use: { ...browser.device, viewport: { width: 1366, height: 768 }, storageState: ADMIN_STATE },
        dependencies: ['setup'],
        testIgnore: [/tc081-visual/, /tc081-screens/, /t17-cross-screen/, /performance\.spec\.ts$/],
      },
      {
        // T-17: the cross-screen tests create assets and categories with hostile names and archive assets. They run
        // after the browser's other tests so they cannot change the counts or the layout those tests read.
        name: `${browser.name}-cross`,
        use: { ...browser.device, viewport: { width: 1366, height: 768 }, storageState: ADMIN_STATE },
        dependencies: [browser.name],
        testMatch: /t17-cross-screen/,
      },
    ]),
    {
      name: 't15-performance',
      use: { ...devices['Desktop Chrome'], viewport: { width: 1366, height: 768 }, storageState: ADMIN_STATE },
      dependencies: ['setup'],
      testMatch: /performance\.spec\.ts$/,
    },
    { name: 'visual', use: { ...devices['Desktop Chrome'], viewport: { width: 1366, height: 768 } }, testMatch: /tc081-visual/ },
    {
      // T-17 TC-081 on every screen: app against the prototype baselines, data masked. Baseline capture
      // (BASELINE=prototype) reads only the prototype, so it needs neither the stack nor the admin session.
      name: 'visual-screens',
      use: {
        ...devices['Desktop Chrome'],
        viewport: { width: 1366, height: 768 },
        storageState: process.env.BASELINE === 'prototype' ? undefined : ADMIN_STATE,
      },
      dependencies: process.env.BASELINE === 'prototype' ? [] : ['setup'],
      testMatch: /tc081-screens/,
    },
  ],
});
