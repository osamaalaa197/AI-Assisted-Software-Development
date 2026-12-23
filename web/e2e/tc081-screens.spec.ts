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
  // Both sides: elements whose size is fixed before the capture, so text that changes width or a list whose rows wrap
  // differently (a live time, names of seeded assets) cannot move the layout. The mask still hides their content.
  pin?: { selector: string; width?: number; height?: number }[];
  // Both sides: inline styles on page elements (outside the region), set before the capture. Used to top-align the
  // sign-in form: centred, its top fell on a fractional pixel (194.41 in the app, 181.91 in the prototype), so the
  // same form rasterised 380 or 381 px tall (round 4, 15.3). Top-aligned at a whole pixel, both sides start the same.
  layout?: { selector: string; style: Record<string, string> }[];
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

// The live clock (dashboard) is masked and pinned to a fixed width: its digits change width with the time and the
// language, which moved the "Last updated" label by 4 px (round-4 measurement, scr02 AR 1366).
const HEAD: Region = {
  id: 'head', selector: '.page-head', mask: ['.count', '.updated .num-t'],
  pin: [{ selector: '.updated .num-t', width: 60 }],
};
const THEAD: Region = { id: 'thead', selector: 'main table thead', minWidth: 821 };
const DIALOG_MASK = ['input', 'select', 'p'];

const SCREENS: Screen[] = [
  {
    id: 'scr01-signin', signedOut: true,
    app: (page, { lang }) => app(page, '/login', lang),
    proto: (page, { lang }) => proto(page, '#/login', lang),
    regions: [{
      id: 'form', selector: '.login-form', mask: ['input'], hidePrototype: ['p.help'],
      layout: [{ selector: '.login-main', style: { 'place-items': 'start center', 'padding-top': '32px' } }],
    }],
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
    // The list is pinned to a fixed height: the app's rows wrap by the length of the seeded names, the prototype's do not.
    // The prototype-only note under the list (Q79) is not hidden: it stays a visible difference until the BO answers.
    regions: [{ id: 'panel', selector: '.note.warn', mask: ['ul'], pin: [{ selector: 'ul', height: 80 }] }],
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
            for (const rule of region.layout ?? []) {
              await page.locator(rule.selector).evaluateAll((els, style) => {
                for (const el of els) for (const [k, v] of Object.entries(style)) (el as HTMLElement).style.setProperty(k, v);
              }, rule.style);
            }
            for (const pin of region.pin ?? []) {
              await target.locator(pin.selector).evaluateAll((els, { width, height }) => {
                for (const el of els) {
                  const style = (el as HTMLElement).style;
                  if (width) { style.display = 'inline-block'; style.width = `${width}px`; }
                  if (height) { style.height = `${height}px`; style.overflow = 'hidden'; }
                }
              }, { width: pin.width, height: pin.height });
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

// TEMPORARY (T-17 round 5 measurement, AI Lead decision 5): the page head at 390 px without the prototype's overflow
// artefact, and the sign-in form box after the top-align (decision 4). Both sides, no assertions. One "M5 " line per
// region. The head is measured in the DOM at the 390 px viewport (no full-page capture, so no reflow at the document's
// scroll width) and captured as an element only (masked like HEAD), base64 in the log. Removed after evidence §16.
const M5 = SCREENS.filter((s) => ['scr01-signin', 'scr03-map', 'scr04-list', 'scr09-categories', 'scr10-users'].includes(s.id));
for (const screen of M5) {
  for (const lang of LANGS) {
    for (const size of WIDTHS) {
      if (screen.id !== 'scr01-signin' && size.width > 1000) continue;
      test.describe(`M5 ${screen.id} ${lang} ${size.name}`, () => {
        if (screen.signedOut) test.use({ storageState: SIGNED_OUT });
        test(`T17_measure5_${screen.id}_${lang}_${size.name}`, async ({ page }) => {
          await page.setViewportSize({ width: size.width, height: size.height });
          const ctx: Ctx = { lang };
          await (fromPrototype ? screen.proto(page, ctx) : screen.app(page, ctx));
          await page.evaluate(() => document.fonts.ready);
          await page.evaluate(() => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done))));
          const side = fromPrototype ? 'proto' : 'app';
          if (screen.id === 'scr01-signin') {
            const region = screen.regions[0]!;
            for (const rule of region.layout ?? []) {
              await page.locator(rule.selector).evaluateAll((els, style) => {
                for (const el of els) for (const [k, v] of Object.entries(style)) (el as HTMLElement).style.setProperty(k, v);
              }, rule.style);
            }
            if (fromPrototype) await page.locator('.login-form p.help').evaluateAll((els) => els.forEach((e) => ((e as HTMLElement).style.display = 'none')));
            const box = await page.locator('.login-form').evaluate((el) => { const r = el.getBoundingClientRect(); return { x: r.x, y: r.y, w: r.width, h: r.height }; });
            console.log('M5 ' + JSON.stringify({ side, screen: screen.id, lang, size: size.name, form: box }));
            return;
          }
          const head = page.locator('.page-head').first();
          const dump = await head.evaluate((root) => {
            const rect = (el: Element | null) => {
              if (!el) return null;
              const r = el.getBoundingClientRect();
              return { x: Math.round(r.x * 10) / 10, y: Math.round(r.y * 10) / 10, w: Math.round(r.width * 10) / 10, h: Math.round(r.height * 10) / 10 };
            };
            const h1 = root.querySelector('h1');
            const count = root.querySelector('.count');
            const lh = h1 ? parseFloat(getComputedStyle(h1).lineHeight) : 0;
            return {
              scrollWidth: document.documentElement.scrollWidth, clientWidth: document.documentElement.clientWidth,
              dir: document.documentElement.dir, head: rect(root), flexWrap: getComputedStyle(root).flexWrap,
              h1: rect(h1), h1LineHeight: lh, h1Lines: h1 && lh ? Math.round(h1.getBoundingClientRect().height / lh) : null,
              h1Text: (h1?.childNodes[0]?.textContent ?? '').trim(),
              count: rect(count), countInsideH1: !!count?.closest('h1'),
              children: Array.from(root.children).map((c) => ({ t: c.tagName.toLowerCase(), cls: String(c.getAttribute('class') ?? ''), ...rect(c) })),
              buttons: Array.from(root.querySelectorAll('a, button')).map((b) => ({ t: (b.textContent ?? '').trim().slice(0, 20), ...rect(b) })),
            };
          });
          const png = await head.screenshot({ mask: [head.locator('.count')], animations: 'disabled', caret: 'hide', scale: 'css' });
          // v2: what sticks out past the viewport (largest first), then the same capture with horizontal overflow hidden on
          // both sides, to tell an RTL scroll offset of the capture from a real difference in the head.
          const outside = await page.evaluate(() => {
            const cw = document.documentElement.clientWidth;
            return Array.from(document.querySelectorAll('body *'))
              .map((el) => ({ el, r: el.getBoundingClientRect() }))
              .filter(({ r }) => r.width > 0 && (r.right > cw + 0.5 || r.left < -0.5))
              .sort((a, b) => b.r.width - a.r.width).slice(0, 12)
              .map(({ el, r }) => ({
                t: el.tagName.toLowerCase(), cls: String(el.getAttribute('class') ?? '').slice(0, 30),
                tx: (el.textContent ?? '').trim().replace(/\s+/g, ' ').slice(0, 50), l: Math.round(r.left), w: Math.round(r.width),
                ws: getComputedStyle(el).whiteSpace, ow: getComputedStyle(el).overflowWrap, ox: getComputedStyle(el).overflowX,
              }));
          });
          await page.evaluate(() => { for (const el of [document.documentElement, document.body]) el.style.setProperty('overflow-x', 'hidden'); window.scrollTo(0, 0); });
          const png2 = await head.screenshot({ mask: [head.locator('.count')], animations: 'disabled', caret: 'hide', scale: 'css' });
          const rows = await page.locator('main table tbody tr').count().catch(() => 0);
          console.log('M5 ' + JSON.stringify({ side, screen: screen.id, lang, size: size.name, ...dump, rows, outside, png: png.toString('base64'), png2: png2.toString('base64') }));
        });
      });
    }
  }
}
