// T-17 part 1 — TC-081 on every screen (task-specs T-17 "Fixed decisions"; AI Lead decision: data masked).
// The T-03 harness (tc081-visual.spec.ts) compares the shell. This spec compares the layout and chrome of the screens'
// bodies — SCR-01…SCR-11 — against the G2 prototype (file version mark read at capture time, see the contact sheet) in AR and EN at 1366 and 390 px, light:
// headings, toolbars, table heads, panels, forms and dialogs, as element captures. Data-bearing parts (numbers, names,
// rows, inputs' values, map) are masked on both sides, so the app's database and the prototype's mock data never
// matter. The threshold is the shared 2 % (playwright.config.ts). Baselines come from the prototype:
//   BASELINE=prototype npx playwright test --project=visual-screens --update-snapshots=all
// SCR-08 is the proximity panel of the edit form: the prototype shows it deterministically for its asset 13 (one copy 4 m away).
import { expect, test, type Page } from '@playwright/test';
import { createAsset, createCategory, offset, RIYADH } from './fixtures';
import { LANGS, openPrototype, SIGNED_OUT, text, useLang, WIDTHS, type Lang } from './support';

const fromPrototype = process.env.BASELINE === 'prototype';

type Region = {
  id: string;
  selector: string;
  mask?: string[];
  minWidth?: number;
  // Prototype only: elements the app does not have, hidden before the prototype is captured so both sides have the same
  // boxes (a mask keeps the box, so the heights would still differ). Used for the sign-in hint line (A).
  hidePrototype?: string[];
};
type Ctx = { lang: Lang; assetId?: number };
type Screen = {
  id: string;
  signedOut?: boolean;
  needsAsset?: boolean;
  withNeighbour?: boolean; // SCR-08: a second asset of the same category 4 m away (the prototype's id 13 has id 900 at 4 m)
  app: (page: Page, ctx: Ctx) => Promise<void>;
  proto: (page: Page, ctx: Ctx) => Promise<void>;
  regions: Region[];
};

/** The prototype: loads the dashboard, reads an asset id from its mock data when the screen needs one, then goes to the screen. */
async function proto(page: Page, hash: string, lang: Lang, after?: (page: Page) => Promise<void>) {
  await openPrototype(page, hash, lang, false);
  await page.locator('main h1, .login-wrap h1').first().waitFor();
  if (after) await after(page);
}
async function protoWithAsset(page: Page, hash: (id: number) => string, lang: Lang, after?: (page: Page) => Promise<void>) {
  await openPrototype(page, '#/dashboard', lang, false);
  const id = (await page.evaluate('assets[0].id')) as number;
  await page.evaluate((h) => { location.hash = h; }, hash(id));
  await page.locator('main h1').first().waitFor();
  if (after) await after(page);
}
async function app(page: Page, path: string, lang: Lang, after?: (page: Page) => Promise<void>) {
  await useLang(page, lang);
  await page.goto(path);
  await page.locator('main h1, .login-wrap h1').first().waitFor();
  await page.waitForLoadState('networkidle');
  if (after) await after(page);
}

const HEAD: Region = { id: 'head', selector: '.page-head', mask: ['.count', '.updated .num-t'] };
const THEAD: Region = { id: 'thead', selector: 'main table thead', minWidth: 821 };
const DIALOG_MASK = ['input', 'select', 'p'];

const SCREENS: Screen[] = [
  {
    id: 'scr01-signin', signedOut: true,
    app: (page, { lang }) => app(page, '/login', lang),
    proto: (page, { lang }) => proto(page, '#/login', lang),
    regions: [{ id: 'form', selector: '.login-form', mask: ['input'], hidePrototype: ['p.help'] }],
  },
  {
    id: 'scr02-dashboard',
    app: (page, { lang }) => app(page, '/', lang),
    proto: (page, { lang }) => proto(page, '#/dashboard', lang),
    regions: [
      HEAD,
      { id: 'total', selector: '.panel.total', mask: ['.v', '.stack', '.st-row b'] },
      { id: 'bycat', selector: '.dash .panel:not(.total) h2' },
    ],
  },
  {
    id: 'scr03-map',
    app: (page, { lang }) => app(page, '/map', lang),
    proto: (page, { lang }) => proto(page, '#/assets', lang),
    regions: [HEAD, { id: 'toolbar', selector: '.toolbar' }],
  },
  {
    id: 'scr04-list',
    app: (page, { lang }) => app(page, '/assets', lang),
    proto: (page, { lang }) => proto(page, '#/assets', lang, (p) => p.locator('button[data-v="list"]').click()),
    regions: [HEAD, { id: 'toolbar', selector: '.toolbar' }, THEAD],
  },
  {
    id: 'scr05-details', needsAsset: true,
    app: (page, { lang, assetId }) => app(page, `/assets/${assetId}`, lang),
    proto: (page, { lang }) => protoWithAsset(page, (id) => `#/asset/${id}`, lang),
    regions: [{ id: 'fields', selector: 'main section.panel >> nth=0', mask: ['dd'] }],
  },
  {
    id: 'scr06-form-new',
    app: (page, { lang }) => app(page, '/assets/new', lang),
    proto: (page, { lang }) => proto(page, '#/new', lang),
    regions: [HEAD, { id: 'fields', selector: 'main form section.panel >> nth=0', mask: ['input', 'select', 'textarea'] }],
  },
  {
    id: 'scr06-form-edit', needsAsset: true,
    app: (page, { lang, assetId }) => app(page, `/assets/${assetId}/edit`, lang),
    proto: (page, { lang }) => protoWithAsset(page, (id) => `#/edit/${id}`, lang),
    regions: [{ id: 'fields', selector: 'main form section.panel >> nth=0', mask: ['input', 'select', 'textarea'] }],
  },
  {
    // The prototype's asset 13 has a same-category copy 3.6–4 m away (seeded near-duplicate), so its edit form shows
    // exactly one neighbour; the app's rows are created by the test (category + asset + neighbour 4 m away).
    id: 'scr08-proximity', needsAsset: true, withNeighbour: true,
    app: (page, { lang, assetId }) => app(page, `/assets/${assetId}/edit`, lang),
    proto: (page, { lang }) => proto(page, '#/edit/13', lang),
    regions: [{ id: 'panel', selector: '.note.warn', mask: ['ul'] }],
  },
  {
    id: 'scr07-delete-dialog', needsAsset: true,
    app: (page, { lang, assetId }) =>
      app(page, `/assets/${assetId}`, lang, (p) => p.getByRole('button', { name: text(lang, 'del') }).first().click()),
    proto: (page, { lang }) => protoWithAsset(page, (id) => `#/asset/${id}`, lang, (p) => p.locator('#delBtn').click()),
    regions: [{ id: 'dialog', selector: 'dialog[open]', mask: DIALOG_MASK }],
  },
  {
    id: 'scr09-categories',
    app: (page, { lang }) => app(page, '/categories', lang),
    proto: (page, { lang }) => proto(page, '#/categories', lang),
    regions: [HEAD, THEAD],
  },
  {
    id: 'scr10-users',
    app: (page, { lang }) => app(page, '/users', lang),
    proto: (page, { lang }) => proto(page, '#/users', lang),
    regions: [HEAD, THEAD],
  },
  {
    id: 'scr11-user-dialog',
    app: (page, { lang }) =>
      app(page, '/users', lang, (p) => p.getByRole('button', { name: text(lang, 'addUser') }).click()),
    proto: (page, { lang }) => proto(page, '#/users', lang, (p) => p.locator('#addU').click()),
    regions: [{ id: 'dialog', selector: 'dialog[open]', mask: DIALOG_MASK }],
  },
];

for (const screen of SCREENS) {
  for (const lang of LANGS) {
    for (const size of WIDTHS) {
      test.describe(`${screen.id} ${lang} ${size.name}`, () => {
        if (screen.signedOut) test.use({ storageState: SIGNED_OUT });
        test(`TC081_screen_${screen.id}_${lang}_${size.name}_matches_the_prototype`, async ({ page }) => {
          await page.setViewportSize({ width: size.width, height: size.height });
          const ctx: Ctx = { lang };
          if (screen.needsAsset && !fromPrototype) {
            const category = await createCategory(page);
            ctx.assetId = (await createAsset(page, category.id, `Asset ${screen.id}`, RIYADH)).id;
            if (screen.withNeighbour) await createAsset(page, category.id, `Neighbour ${screen.id}`, offset(4));
          }
          await (fromPrototype ? screen.proto(page, ctx) : screen.app(page, ctx));
          // Fonts loaded and two frames drawn: nothing may still be moving when the element is captured. A dialog
          // fades in over 0.2 s (dialog.css), so the finite animations that are running are awaited as well (the
          // second capture of scr07 AR 390 caught the fade in the middle).
          await page.evaluate(() => document.fonts.ready);
          await page.evaluate(() => Promise.all(
            document.getAnimations()
              .filter((a) => a.playState === 'running' && a.effect?.getComputedTiming().iterations !== Infinity)
              .map((a) => a.finished.catch(() => undefined)),
          ));
          await page.evaluate(() => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done))));
          for (const region of screen.regions) {
            if (region.minWidth && size.width < region.minWidth) continue;
            const target = page.locator(region.selector).first();
            const name = `screens-${screen.id}-${region.id}-${lang}-${size.name}.png`;
            if (fromPrototype && region.hidePrototype) {
              await target.locator(region.hidePrototype.join(', ')).evaluateAll((els) => {
                for (const el of els) (el as HTMLElement).style.display = 'none';
              });
            }
            const mask = (region.mask ?? []).map((selector) => target.locator(selector));
            if (size.width < 1000) {
              // 390 px (E1): the prototype's forms are wider than the screen (432–506 px), so an element capture would
              // compare different widths. Both sides are cropped to the same strip: the viewport's full width and the
              // element's own top and height. The page is scrolled to the top, so the box is in document coordinates.
              await page.evaluate(() => window.scrollTo(0, 0));
              const box = await target.boundingBox();
              if (!box) throw new Error(`no box for ${region.selector}`);
              await expect.soft(page).toHaveScreenshot(name, {
                fullPage: true,
                clip: { x: 0, y: box.y, width: size.width, height: box.height },
                mask,
              });
            } else {
              await expect.soft(target).toHaveScreenshot(name, { mask });
            }
          }
        });
      });
    }
  }
}

// TEMPORARY (T-17 round 3 measurement, removed after the numbers are recorded): controls below 44 px at each size,
// the dashboard heading and total-panel geometry (B), the proximity panel (F). Logs only, never asserts.
const MEASURE3: [string, Lang, number][] = [
  ['scr01-signin', 'ar', 390], ['scr02-dashboard', 'ar', 390], ['scr02-dashboard', 'ar', 1366], ['scr02-dashboard', 'en', 1366],
  ['scr03-map', 'ar', 390], ['scr04-list', 'ar', 390], ['scr04-list', 'en', 390],
  ['scr06-form-new', 'en', 390], ['scr06-form-edit', 'ar', 390], ['scr07-delete-dialog', 'ar', 390],
  ['scr09-categories', 'ar', 390], ['scr10-users', 'ar', 390], ['scr11-user-dialog', 'ar', 390],
  ['scr08-proximity', 'ar', 390], ['scr08-proximity', 'en', 390], ['scr08-proximity', 'ar', 1366], ['scr08-proximity', 'en', 1366],
];
for (const [id, lang, width] of MEASURE3) {
  test(`T17_measure3_${id}_${lang}_${width}`, async ({ page }) => {
    const size = WIDTHS.find((w) => w.width === width)!;
    await page.setViewportSize({ width: size.width, height: size.height });
    const screen = SCREENS.find((s) => s.id === id)!;
    const ctx: Ctx = { lang };
    if (screen.needsAsset && !fromPrototype) {
      const category = await createCategory(page);
      ctx.assetId = (await createAsset(page, category.id, `Measure3 ${id}`, RIYADH)).id;
      if (screen.withNeighbour) await createAsset(page, category.id, `Neighbour3 ${id}`, offset(4));
    }
    await (fromPrototype ? screen.proto(page, ctx) : screen.app(page, ctx));
    await page.evaluate(() => document.fonts.ready);
    await page.evaluate(() => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done))));
    const data = await page.evaluate(() => {
      const r = (el: Element) => { const b = el.getBoundingClientRect(); return { x: Math.round(b.x), y: Math.round(b.y), w: Math.round(b.width), h: Math.round(b.height) }; };
      const cs = (el: Element) => getComputedStyle(el);
      const cls = (el: Element) => String(el.getAttribute('class') ?? '').slice(0, 40);
      const txt = (el: Element) => (el.textContent ?? '').replace(/\s+/g, ' ').trim().slice(0, 40);
      // 1. every visible control with a height below 44 px, in header, nav and main
      const controls = Array.from(document.querySelectorAll('header *, nav *, main *'))
        .filter((el) => ['A', 'BUTTON', 'INPUT', 'SELECT', 'TEXTAREA', 'SUMMARY'].includes(el.tagName) || el.getAttribute('role') === 'button')
        .filter((el) => { const b = el.getBoundingClientRect(); return b.width > 0 && b.height > 0 && cs(el).display !== 'none' && cs(el).visibility !== 'hidden'; })
        .map((el) => ({ tag: el.tagName.toLowerCase(), type: (el as HTMLInputElement).type ?? '', cls: cls(el), txt: txt(el), ...r(el), mh: cs(el).minHeight, pad: cs(el).paddingTop + '/' + cs(el).paddingBottom }))
        .filter((c) => c.h < 44);
      const out: Record<string, unknown> = { viewport: innerWidth, controlsBelow44: controls, controlsCount: document.querySelectorAll('main button').length };
      // 2. dashboard: heading, total panel, status rows, updated label (B)
      const total = document.querySelector('.panel.total');
      if (total) {
        const tb = total.getBoundingClientRect();
        out.total = { ...r(total), children: Array.from(total.children).map((c) => ({ tag: c.tagName.toLowerCase(), cls: cls(c), top: Math.round(c.getBoundingClientRect().top - tb.top), ...r(c), mt: cs(c).marginTop, mb: cs(c).marginBottom, fs: cs(c).fontSize, lh: cs(c).lineHeight })) };
        const rows = document.querySelector('.st-rows');
        if (rows) { const rb = rows.getBoundingClientRect(); out.statusRows = { ...r(rows), mt: cs(rows).marginTop, kids: Array.from(rows.children).map((c) => ({ top: Math.round(c.getBoundingClientRect().top - rb.top), ...r(c), mt: cs(c).marginTop, mb: cs(c).marginBottom, pad: cs(c).paddingTop + '/' + cs(c).paddingBottom, mh: cs(c).minHeight })) }; }
      }
      out.h2s = Array.from(document.querySelectorAll('.dash h2, main h2')).slice(0, 4).map((el) => ({ txt: txt(el), cls: cls(el), ...r(el), fs: cs(el).fontSize, fw: cs(el).fontWeight, lh: cs(el).lineHeight, mt: cs(el).marginTop, mb: cs(el).marginBottom }));
      const upd = document.querySelector('.updated');
      if (upd) {
        const t = upd.querySelector('.num-t');
        const tn = upd.firstChild as Text | null;
        const range = document.createRange(); if (tn) range.selectNodeContents(tn);
        out.updated = { text: txt(upd), timeText: t ? (t.textContent ?? '') : null, timeBox: t ? r(t) : null, labelBox: tn ? (() => { const b = range.getBoundingClientRect(); return { x: Math.round(b.x), w: Math.round(b.width), h: Math.round(b.height) }; })() : null, box: r(upd) };
      }
      // 3. proximity panel (F)
      const note = document.querySelector('main .note.warn, main .note.ok');
      if (note) {
        const nb = note.getBoundingClientRect();
        out.proximity = { cls: cls(note), ...r(note), kids: Array.from(note.querySelectorAll(':scope > div > *, :scope > *')).map((c) => ({ tag: c.tagName.toLowerCase(), cls: cls(c), top: Math.round(c.getBoundingClientRect().top - nb.top), ...r(c), fs: cs(c).fontSize, lh: cs(c).lineHeight, txt: txt(c) })) , text: (note.textContent ?? '').replace(/\s+/g, ' ').trim().slice(0, 240) };
      }
      return out;
    });
    console.log('T17MEASURE3 ' + JSON.stringify({ side: fromPrototype ? 'prototype' : 'app', id, lang, width, data }));
  });
}
