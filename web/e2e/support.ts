// Shared E2E helpers: the screens of the shell, language setup, axe, and the G2 prototype loaded fully offline.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import AxeBuilder from '@axe-core/playwright';
import { expect, type APIRequestContext, type Locator, type Page } from '@playwright/test';

export type Lang = 'ar' | 'en';
export const LANGS: Lang[] = ['ar', 'en'];
export const WIDTHS = [
  { name: '1366', width: 1366, height: 768 },
  { name: '390', width: 390, height: 844 },
];
/** Shell screens: the app route and the prototype hash route of the same section (G2 v1.4.4). */
export const SHELL_SCREENS = [
  { id: 'dashboard', app: '/', prototype: '#/dashboard' },
  { id: 'assets', app: '/assets', prototype: '#/assets' },
  { id: 'add', app: '/assets/new', prototype: '#/new' },
  { id: 'categories', app: '/categories', prototype: '#/categories' },
  { id: 'users', app: '/users', prototype: '#/users' },
];

const here = dirname(fileURLToPath(import.meta.url));
const web = join(here, '..');
const repo = join(web, '..');
export const strings: Record<Lang, Record<string, unknown>> = {
  ar: JSON.parse(readFileSync(join(web, 'src/shared/lib/i18n/ar.json'), 'utf8')),
  en: JSON.parse(readFileSync(join(web, 'src/shared/lib/i18n/en.json'), 'utf8')),
};
export const text = (lang: Lang, key: string) => strings[lang][key] as string;

/**
 * The E2E admin: the first admin of the run's .env (CI passes the throw-away values, T-05 Q2). The session saved by
 * auth.setup.ts is used by every Chromium/WebKit test unless the test opens a signed-out context itself.
 */
export const ADMIN = {
  username: process.env.E2E_ADMIN_USERNAME ?? '',
  password: process.env.E2E_ADMIN_PASSWORD ?? '',
};
export const ADMIN_STATE = join(here, '.auth/admin.json');
export const SIGNED_OUT = { cookies: [], origins: [] };

/** POST /api/auth/login with the app's Origin (T-04 Q2), as the browser sends it. */
export async function signInByApi(request: APIRequestContext, username: string, password: string) {
  if (!username || !password) throw new Error('Set E2E_ADMIN_USERNAME and E2E_ADMIN_PASSWORD (the first admin of .env).');
  const origin = new URL((await request.get('/api/health')).url()).origin;
  const response = await request.post('/api/auth/login', { data: { username, password }, headers: { Origin: origin } });
  expect(response.status(), 'sign-in of the E2E admin').toBe(204);
}

/** The prototype's mock Admin (G2 v1.4.4), shown in the header of the TC-081 baselines. */
export const PROTOTYPE_ADMIN = { id: 1, fullName: 'خالد العتيبي', username: 'khalid', role: 'ADMIN' };

/** Answers GET /api/auth/me in the browser only (T-05 Q1/Q2): for UI-only checks; the server enforces roles. */
export async function fakeSession(page: Page, me: { id: number; fullName: string; username: string; role: string }) {
  await page.route('**/api/auth/me', (route) => route.fulfill({ json: me }));
}

/** Language chosen before the page loads (as a returning user). */
export async function useLang(page: Page, lang: Lang) {
  await page.addInitScript((l) => localStorage.setItem('ga_lang', l), lang);
}

/**
 * Waits until a dialog or sheet has finished appearing: every finite animation on the element and its subtree has
 * ended (infinite ones, such as a skeleton pulse, are ignored). The app's dialogs fade in over 0.2 s (dialog.css,
 * dlg-pop); during the fade the text colour is a blend with the background, so axe would report a contrast the page
 * never shows at rest (TC-016 on WebKit, D-63 Q3; TC-034 on WebKit, T-17 round 4). Call it after the dialog is
 * visible and before expectNoAxeViolations. An element with no animation returns at once.
 */
export async function waitForDialogSettled(dialog: Locator) {
  await expect(dialog).toBeVisible();
  await dialog.evaluate(async (el) => {
    await Promise.all(
      el.getAnimations({ subtree: true })
        .filter((a) => a.effect?.getComputedTiming().iterations !== Infinity)
        .map((a) => a.finished.catch(() => undefined)),
    );
  });
}

/** WCAG 2.1 AA automated check (axe), clean = no violation. */
export async function expectNoAxeViolations(page: Page) {
  const result = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();
  // A colour-contrast violation names the two colours and the ratio, so a one-off failure can be judged from the report.
  const detail = (n: (typeof result.violations)[number]['nodes'][number]) => {
    const d = n.any[0]?.data as { fgColor?: string; bgColor?: string; contrastRatio?: number; expectedContrastRatio?: string } | undefined;
    return d?.contrastRatio ? `${n.target.join(' ')} [${n.html.slice(0, 120)}] fg ${d.fgColor} bg ${d.bgColor} ratio ${d.contrastRatio} (needs ${d.expectedContrastRatio})` : n.target.join(' ');
  };
  expect(result.violations.map((v) => `${v.id}: ${v.nodes.map(detail).join(', ')}`)).toEqual([]);
}

/** Collects every Content-Security-Policy refusal the browser logs on this page (nothing is allowed to be ignored). */
export function watchCspViolations(page: Page): string[] {
  const violations: string[] = [];
  page.on('console', (message) => {
    if (/content security policy/i.test(message.text())) violations.push(message.text().slice(0, 300));
  });
  return violations;
}

/** Only the shell is compared in T-03 (Q7): the page body is hidden on both sides. */
export const HIDE_BODY = 'main { display: none !important; }';

const BLANK_TILE = readFileSync(join(here, 'tiles/blank-256.png'));
const file = (path: string) => readFileSync(path);
const fontCss = () =>
  ['400', '500', '600', '700']
    .map((w) => readFileSync(join(web, `node_modules/@fontsource/ibm-plex-sans-arabic/${w}.css`), 'utf8'))
    .join('\n')
    .replace(/url\(\.\/files\//g, 'url(https://fonts.gstatic.com/fontsource/');

/**
 * Opens a prototype screen with no third-party request (ADR-006): the page, Leaflet and the font come from the
 * repository and node_modules, tiles are one blank PNG, anything else is refused. Proposals off, light, Admin.
 */
export async function openPrototype(page: Page, hash: string, lang: Lang, hideBody = true) {
  await page.route('**/*', async (route) => {
    const url = new URL(route.request().url());
    const name = url.pathname.split('/').pop() ?? '';
    if (url.host === 'prototype.test') {
      return route.fulfill({ body: file(join(repo, 'docs/02-product-design/prototype/index.html')), contentType: 'text/html; charset=utf-8' });
    }
    if (url.host === 'unpkg.com' && url.pathname.startsWith('/leaflet@1.9.4/dist/')) {
      return route.fulfill({ body: file(join(web, 'node_modules/leaflet/dist', url.pathname.slice('/leaflet@1.9.4/dist/'.length))), contentType: name.endsWith('.css') ? 'text/css' : name.endsWith('.png') ? 'image/png' : 'text/javascript' });
    }
    if (url.host === 'unpkg.com' && url.pathname.startsWith('/leaflet.markercluster@1.5.3/dist/')) {
      return route.fulfill({ body: file(join(web, 'node_modules/leaflet.markercluster/dist', name)), contentType: name.endsWith('.css') ? 'text/css' : 'text/javascript' });
    }
    if (url.host === 'fonts.googleapis.com') return route.fulfill({ body: fontCss(), contentType: 'text/css' });
    if (url.host === 'fonts.gstatic.com' && url.pathname.startsWith('/fontsource/')) {
      return route.fulfill({ body: file(join(web, 'node_modules/@fontsource/ibm-plex-sans-arabic/files', name)), contentType: name.endsWith('.woff2') ? 'font/woff2' : 'font/woff' });
    }
    if (url.host.endsWith('tile.openstreetmap.org')) return route.fulfill({ body: BLANK_TILE, contentType: 'image/png' });
    return route.abort();
  });
  await page.addInitScript((l) => {
    localStorage.setItem('ga_lang', l);
    localStorage.setItem('ga_cr', '0');
    localStorage.setItem('ga_theme', 'light');
  }, lang);
  await page.goto(`https://prototype.test/index.html${hash}`);
  await page.addStyleTag({ content: `.proto-bar { display: none !important; } ${hideBody ? HIDE_BODY : ''}` });
  await page.evaluate(() => document.fonts.ready);
}

/**
 * Opens an app screen for the visual comparison: same language, body hidden, fonts loaded. The app's CSP
 * (style-src 'self') refuses an injected <style>, so the body is hidden through the element's style instead.
 * The header shows the prototype's user, as in the baselines (T-05 Q2): the session answer is faked in the browser.
 */
export async function openApp(page: Page, path: string, lang: Lang) {
  await fakeSession(page, PROTOTYPE_ADMIN);
  await useLang(page, lang);
  await page.goto(path);
  await page.locator('h1').waitFor();
  await page.locator('main').evaluate((main) => main.style.setProperty('display', 'none', 'important'));
  await page.evaluate(() => document.fonts.ready);
}
