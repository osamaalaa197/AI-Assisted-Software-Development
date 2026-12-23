// TEMPORARY (T-17 round 6 measurement, AI Lead decisions 4 and 5): no assertions. Runs only in the chromium-cross
// project (after the other tests, like the cross-screen tests, because it adds categories with hostile names).
// M6-CAT: /categories at 390 px, AR and EN: page width, column widths and, per column, the cells with the widest
// unbroken run (min-content), before and after adding one category with the cross-screen names; then a DOM-only probe
// (one row kept, its two names replaced) that finds the unbroken length at which the page passes 390 px.
// M6-PH: computed ::placeholder colour of the search box and the two date inputs (1366 px popover, 390 px sheet).
// One "M6 " line per measurement. Removed after it is recorded in evidence §17.
import { test, type Page } from '@playwright/test';
import { createCategory, hostile, hostileScript } from './fixtures';
import { LANGS, text, useLang, type Lang } from './support';

const chromiumOnly = () => test.skip(test.info().project.name !== 'chromium-cross', 'measured on Chromium only');

const log = (data: Record<string, unknown>) => console.log('M6 ' + JSON.stringify(data));

async function tableState(page: Page) {
  return page.evaluate(() => {
    const cw = document.documentElement.clientWidth;
    const table = document.querySelector('main table');
    const probe = document.createElement('span');
    probe.style.cssText = 'position:absolute;visibility:hidden;white-space:nowrap';
    document.body.append(probe);
    // The widest unbroken run of a cell's text, in the cell's own font (what sets the column's minimum width).
    const longest = (cell: Element) => {
      const cs = getComputedStyle(cell);
      probe.style.font = cs.font;
      probe.style.letterSpacing = cs.letterSpacing;
      let best = { word: '', w: 0 };
      for (const word of (cell.textContent ?? '').split(/\s+/).filter(Boolean)) {
        probe.textContent = word;
        const w = probe.getBoundingClientRect().width;
        if (w > best.w) best = { word, w: Math.round(w) };
      }
      return best;
    };
    const ths = Array.from(table?.querySelectorAll('thead tr > *') ?? []).map((c) => Math.round(c.getBoundingClientRect().width));
    const rows = Array.from(table?.querySelectorAll('tbody tr') ?? []);
    const columns = [0, 1].map((col) => rows
      .map((tr) => { const cell = tr.children[col]!; const l = longest(cell); return { text: (cell.textContent ?? '').slice(0, 60), len: l.word.length, word: l.word.slice(0, 40), wordPx: l.w, cellPx: Math.round(cell.getBoundingClientRect().width) }; })
      .sort((a, b) => b.wordPx - a.wordPx).slice(0, 4));
    const cellStyle = table?.querySelector('tbody td') ? (() => { const s = getComputedStyle(table.querySelector('tbody td')!); return { overflowWrap: s.overflowWrap, wordBreak: s.wordBreak, whiteSpace: s.whiteSpace, paddingInline: s.paddingInlineStart, font: s.font }; })() : null;
    probe.remove();
    return {
      scrollWidth: document.documentElement.scrollWidth, clientWidth: cw, rows: rows.length,
      table: table ? Math.round(table.getBoundingClientRect().width) : 0, ths, cellStyle, widestNameAr: columns[0], widestNameEn: columns[1],
    };
  });
}

/** DOM only: keeps the first row, hides the others and puts the given names in its two name cells; returns the page width. */
async function probeWidth(page: Page, nameAr: string, nameEn: string) {
  return page.evaluate(({ nameAr, nameEn }) => {
    const rows = Array.from(document.querySelectorAll<HTMLTableRowElement>('main table tbody tr'));
    rows.forEach((r, i) => { r.style.display = i === 0 ? '' : 'none'; });
    const [ar, en] = [rows[0]!.children[0]!.querySelector('bdi')!, rows[0]!.children[1]!.querySelector('bdi')!];
    ar.textContent = nameAr;
    en.textContent = nameEn;
    const table = document.querySelector('main table')!;
    return { scrollWidth: document.documentElement.scrollWidth, table: Math.round(table.getBoundingClientRect().width),
      ar: Math.round(rows[0]!.children[0]!.getBoundingClientRect().width), en: Math.round(rows[0]!.children[1]!.getBoundingClientRect().width) };
  }, { nameAr, nameEn });
}

const LATIN = 'abcdefghij';
const ARABIC = 'ابتثجحخدذر';
const run = (unit: string, n: number) => unit.repeat(Math.ceil(n / unit.length)).slice(0, n);
const LENGTHS = [10, 15, 20, 22, 25, 28, 31, 35, 40, 50, 100];
const SPACED_EN = 'Street lights and traffic signs near the main road of the eastern district by the old market gate.'.slice(0, 100);
const SPACED_AR = 'أعمدة الإنارة واللوحات الإرشادية قرب الطريق الرئيسي في الحي الشرقي عند بوابة السوق القديم والحديقة'.slice(0, 100);

test('T17_measure6_categories_overflow_at_390', async ({ page }) => {
  chromiumOnly();
  await page.setViewportSize({ width: 390, height: 844 });
  for (const lang of LANGS) {
    await useLang(page, lang as Lang);
    await page.goto('/categories');
    await page.getByRole('heading', { level: 1, name: text(lang, 'categories') }).waitFor();
    await page.locator('main table tbody tr').first().waitFor();
    log({ m: 'cat-before', lang, ...(await tableState(page)) });
  }
  const tag = `m6-${Date.now().toString(36)}`;
  const names = { nameAr: hostileScript(`${tag} ع`), nameEn: hostile(`${tag} en`) };
  await createCategory(page, names);
  for (const lang of LANGS) {
    await useLang(page, lang as Lang);
    await page.goto('/categories');
    await page.locator('main table tbody tr').filter({ hasText: tag }).first().waitFor();
    log({ m: 'cat-after', lang, added: names, ...(await tableState(page)) });
    const probes: Record<string, unknown>[] = [];
    const add = async (label: string, ar: string, en: string) => { probes.push({ label, arLen: ar.length, enLen: en.length, ...(await probeWidth(page, ar, en)) }); };
    await add('short names (control)', 'الأشجار', 'Trees');
    await add('cross-screen names', names.nameAr, names.nameEn);
    await add('hostile EN only', 'الأشجار', names.nameEn);
    await add('hostile AR only', names.nameAr, 'Trees');
    await add('100 chars with spaces, both', SPACED_AR, SPACED_EN);
    for (const n of LENGTHS) await add(`unbroken Latin ${n} in nameEn`, 'الأشجار', run(LATIN, n));
    for (const n of LENGTHS) await add(`unbroken Arabic ${n} in nameAr`, run(ARABIC, n), 'Trees');
    log({ m: 'cat-probe', lang, probes });
  }
});

async function placeholders(page: Page) {
  return page.evaluate(() => {
    const muted = getComputedStyle(document.documentElement).getPropertyValue('--muted').trim();
    const inputs = Array.from(document.querySelectorAll<HTMLInputElement>('input[placeholder]')).filter((i) => i.getClientRects().length > 0);
    return { muted, inputs: inputs.map((i) => ({
      id: i.id, type: i.type, placeholder: i.placeholder, inField: !!i.closest('.field'), parent: String(i.parentElement?.className ?? ''),
      placeholderColour: getComputedStyle(i, '::placeholder').color, textColour: getComputedStyle(i).color,
    })) };
  });
}

for (const lang of LANGS) {
  test(`T17_measure6_placeholder_colours_${lang}`, async ({ page }) => {
    chromiumOnly();
    await useLang(page, lang);
    await page.setViewportSize({ width: 1366, height: 768 });
    await page.goto('/assets');
    await page.getByRole('heading', { level: 1 }).waitFor();
    await page.getByRole('button', { name: text(lang, 'regRange') }).click();
    await page.locator(`input[placeholder="${text(lang, 'datePh')}"]`).first().waitFor();
    log({ m: 'ph', lang, size: '1366 (date popover open)', ...(await placeholders(page)) });

    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/assets');
    await page.getByRole('heading', { level: 1 }).waitFor();
    await page.getByRole('button', { name: new RegExp(`^${text(lang, 'filters')}`) }).click();
    await page.getByRole('dialog', { name: text(lang, 'filters'), exact: true }).waitFor();
    log({ m: 'ph', lang, size: '390 (filter sheet open)', ...(await placeholders(page)) });
  });
}
