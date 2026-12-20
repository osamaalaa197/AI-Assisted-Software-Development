// Writes src/shared/lib/i18n/{ar,en}.json from the two approved sources — never typed by hand (task-specs T-03, Q4, Q5):
//  1. the G2 prototype's AR/EN string table `T` and plural table `PLF` (docs/02-product-design/prototype/index.html),
//     evaluated in Node's vm sandbox; function entries become i18next templates ({{n}}), inline HTML becomes
//     <Trans> tags (<1>…</1>), PLF becomes CLDR plural keys (_zero … _other); keys of the CR proposals are left out;
//  2. the rows of ui-spec §6 (docs/02-product-design/ui-spec.md) as errors.<CODE>[.<field>] keys.
// Then it checks: both languages have the same keys, and every error code of api-contract §Errors (plus 413, 429,
// 500, network error and Retry) has a message — otherwise it exits 1, which fails the build.
// Usage: node scripts/extract-strings.mjs [--check] [--dry-run] [--ui-spec <path>]
//   --check: also exit 1 when the committed JSON is stale · --dry-run: write nothing · --ui-spec: another ui-spec file (tests)
import { readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import vm from 'node:vm';

const root = fileURLToPath(new URL('../../', import.meta.url));
const out = (lang) => fileURLToPath(new URL(`../src/shared/lib/i18n/${lang}.json`, import.meta.url));
const read = (path) => readFileSync(root + path, 'utf8').replace(/\r\n/g, '\n');
const option = (name) => {
  const i = process.argv.indexOf(name);
  return i > 0 ? process.argv[i + 1] : undefined;
};
const uiSpecPath = option('--ui-spec');
const problems = [];

// Keys used only by the change-request proposals CR-01…CR-05 (ui-spec §11, §12; design-system README §2
// "Not in the design system"). In-scope v1.2 keys (updated, refresh, copy, copied, clearAll, remove) are kept.
const PROPOSAL_ONLY = new Set([
  'proposal', 'dark', 'light', 'explore', 'exploreSub', 'region', 'allRegions', 'period', 'allTime', 'd30', 'd90', 'reset',
  'attention', 'attentionSub', 'outNow', 'outSub', 'new30', 'vsPrev', 'photoDone', 'photoSub', 'insights', 'insightsSub',
  'insCat', 'insCatSub', 'insRg', 'insRgSub', 'insPh', 'insPhSub', 'insTr', 'insTrSub', 'insNone', 'matrix', 'matrixSub',
  'rate', 'tot', 'trendT', 'trendSub', 'byRegion', 'byRegionSub', 'months', 'mStreet', 'mSat', 'mMarkers', 'mHeat', 'heatT',
  'low', 'high', 'noPhotoF', 'adv', 'advSub', 'hot', 'hotSub', 'hotRow', 'onMap', 'dup', 'dupSub', 'dupN', 'dupNone', 'rxc',
  'rxcSub', 'comp', 'compSub', 'withPhoto', 'withNotes', 'layers', 'lRegions', 'lGrid', 'lDups', 'lRecent', 'lNoph',
  'colorBy', 'cStatus', 'cCat', 'inView', 'attShort', 'dupBadge', 'mapPanel', 'mapSettings', 'mapView', 'legend', 'gridLg',
  'dupLg', 'recentLg', 'nophLg', 'asset',
]);

// ui-spec §6 "Rule" column → key (Q5). A row that is not listed here fails the run, so a new row cannot be lost.
const ERROR_ROWS = {
  'Required': 'REQUIRED.general',
  'Name length': 'MAX_LENGTH.name',
  'Notes length': 'MAX_LENGTH.notes',
  'Photo type': 'PHOTO_TYPE',
  'Photo size': 'PHOTO_SIZE',
  'Location missing': 'REQUIRED.location',
  'Outside KSA': 'OUTSIDE_KSA',
  'Category name taken': 'CATEGORY_NAME_TAKEN',
  'Category in use': 'CATEGORY_IN_USE',
  'Username taken': 'USERNAME_TAKEN',
  'Login failed': 'INVALID_CREDENTIALS',
  'Self-change': ['SELF_ROLE_CHANGE', 'SELF_DEACTIVATE'],
  'Last admin': 'LAST_ACTIVE_ADMIN',
  'Photo dimensions (`PHOTO_DIMENSIONS`)': 'PHOTO_DIMENSIONS',
  'Request too large (413)': 'http413',
  'Changed by someone else (`CONFLICT`)': 'CONFLICT',
  'Too many attempts (429)': 'http429',
  'Invalid value (`INVALID_VALUE`, general)': 'INVALID_VALUE.general',
  'Date does not exist (SCR-04 registration-date fields, client-side, e.g. `31/02/2026`)': 'INVALID_DATE', // client-side only: not an API code
  'Date range (`INVALID_VALUE` on `from`/`to`)': 'INVALID_VALUE.dateRange',
  'Username format (`INVALID_VALUE` on username)': 'INVALID_VALUE.username',
  'Invalid location (`INVALID_COORDINATE`)': 'INVALID_COORDINATE',
  'Network error (with Retry button)': 'network',
  'Retry button': 'retry',
  'Reload button (asset form, on CONFLICT)': 'reload',
  'Unexpected error (500)': 'http500',
  'Proximity count (asset form, SCR-08 heading)': 'proxCount',
  'Proximity checking (asset form, while the check runs)': 'proxChecking',
  'Proximity check failed (asset form, saving still allowed)': 'proxFailed',
  'Proximity list capped (asset form, 20 closest shown)': 'proxCapped',
  'Proximity link opens a new tab (asset form, Open link)': 'proxNewTab',
  'Could not delete asset (SCR-07 dialog, other errors)': 'ARCHIVE_FAILED', // client-side only: not an API code (D-57)
};
const NON_API_KEYS = ['http413', 'http429', 'http500', 'network', 'retry', 'reload', 'proxCount', 'proxChecking', 'proxFailed', 'proxCapped', 'proxNewTab'];
// ui-spec §6 rows that are screen texts, not error messages (AI Lead decision 2026-12-20, D-58): they become
// top-level keys. Keys of the prototype table must not clash with them.
const SCREEN_ROWS = {
  'Dashboard: no assets yet (SCR-02 empty state)': 'dashEmpty',
  'Dashboard: indicators could not load (SCR-02 error state, with Retry)': 'dashLoadError',
};
// api-contract v1.4 codes shown by their HTTP status with that status's message (task-specs T-04 Q1, D-46); the same
// list as BY_STATUS in src/shared/api/errors.ts. They need no ui-spec §6 row; any other code still does.
const BY_STATUS = {
  UNAUTHENTICATED: 'http500', // 401 → sign-in page (T-05)
  FORBIDDEN: 'http500', // 403 → 403 page (T-05)
  ANTIFORGERY_INVALID: 'http500', // fresh token + one retry first (T-05)
  TOO_MANY_ATTEMPTS: 'http429',
  INTERNAL_ERROR: 'http500',
};

// ---------- 1. prototype table ----------
function slice(html, start, end) {
  const from = html.indexOf(start);
  const to = html.indexOf(end, from);
  if (from < 0 || to < 0) throw new Error(`prototype: cannot find "${start}" … "${end}"`);
  return html.slice(from, to);
}
const html = read('docs/02-product-design/prototype/index.html');
const code = `${slice(html, 'const T={', '\nlet lang=')}\n${slice(html, 'const PLF=', '\nconst initials')}\n;({ T, PLF })`;

function tablesFor(lang) {
  // Number helpers the table calls, as in the prototype (D-11): constants get the language's digits;
  // placeholders ("{{n}}") pass through unchanged.
  const locale = lang === 'ar' ? 'ar-SA' : 'en-US';
  const fmtN = (n) => (typeof n === 'number' ? n.toLocaleString(locale) : String(n));
  const digits = (x) => (lang === 'ar' ? String(x).replace(/[0-9]/g, (d) => '٠١٢٣٤٥٦٧٨٩'[Number(d)]) : String(x));
  return vm.runInNewContext(code, { fmtN, digits }, { timeout: 1000 });
}

function params(fn) {
  const source = fn.toString();
  const match = source.match(/^\s*(?:\(([^)]*)\)|([A-Za-z_$][\w$]*))\s*=>/);
  if (!match) throw new Error(`cannot read the parameters of ${source.slice(0, 40)}`);
  return (match[1] ?? match[2]).split(',').map((p) => p.trim()).filter(Boolean);
}

/** Inline HTML tags → numbered <Trans> tags; anything else that looks like HTML fails. */
function toTrans(text, key) {
  let index = 0;
  const numbers = new Map();
  const result = text.replace(/<(\/?)([a-z]+)>/g, (_, close, tag) => {
    if (!close) numbers.set(tag, ++index);
    const n = numbers.get(tag);
    if (n === undefined) throw new Error(`${key}: closing </${tag}> without opening tag`);
    return `<${close}${n}>`;
  });
  if (/<(?!\/?\d+>)/.test(result)) problems.push(`${key}: unsupported markup in "${text}"`);
  return result;
}

function fromPrototype(lang) {
  const { T, PLF } = tablesFor(lang);
  const strings = {};
  for (const [key, value] of Object.entries(T[lang])) {
    if (PROPOSAL_ONLY.has(key)) continue;
    let text;
    if (typeof value === 'function') {
      const names = params(value);
      text = value(...names.map((name) => `{{${name}}}`));
    } else if (typeof value === 'string') {
      text = value;
    } else {
      problems.push(`prototype key "${key}" (${lang}) is neither text nor a function`);
      continue;
    }
    strings[key] = toTrans(text, key);
  }
  for (const [name, forms] of Object.entries(PLF)) {
    for (const [category, text] of Object.entries(forms[lang])) {
      strings[`${name}_${category}`] = text.replace('{n}', '{{count, num}}');
    }
  }
  return strings;
}

// ---------- 2. ui-spec §6 ----------
function fromUiSpec() {
  const spec = uiSpecPath ? readFileSync(uiSpecPath, 'utf8').replace(/\r\n/g, '\n') : read('docs/02-product-design/ui-spec.md');
  const section = slice(spec, '## 6.', '\n## 7.');
  const rows = section.split('\n').filter((line) => line.startsWith('| ') && !line.startsWith('| Rule') && !line.startsWith('|---'));
  const errors = { ar: {}, en: {} };
  const screens = { ar: {}, en: {} };
  for (const row of rows) {
    const [rule, ar, en] = row.split('|').slice(1, 4).map((cell) => cell.trim());
    const screenKey = SCREEN_ROWS[rule];
    if (screenKey) {
      for (const [lang, text] of [['ar', ar], ['en', en]]) screens[lang][screenKey] = text;
      continue;
    }
    const keys = ERROR_ROWS[rule];
    if (!keys) {
      problems.push(`ui-spec §6 row "${rule}" has no key in ERROR_ROWS (scripts/extract-strings.mjs)`);
      continue;
    }
    for (const key of [keys].flat()) {
      for (const [lang, text] of [['ar', ar], ['en', en]]) {
        const value = text.replace(/\{(\w+)\}/g, '{{$1}}');
        const [code, field] = key.split('.');
        if (field) (errors[lang][code] ??= {})[field] = value;
        else errors[lang][code] = value;
      }
    }
  }
  for (const rule of [...Object.keys(ERROR_ROWS), ...Object.keys(SCREEN_ROWS)]) {
    if (!rows.some((row) => row.startsWith(`| ${rule} |`))) problems.push(`ui-spec §6 has no row "${rule}" any more`);
  }
  return { errors, screens };
}

// ---------- 3. checks ----------
function apiCodes() {
  const contract = read('docs/03-engineering/api-contract.md');
  const section = slice(contract, '## Errors', '\n## Conventions');
  const codes = new Set();
  for (const line of section.split('\n').filter((l) => l.startsWith('| `'))) {
    const first = line.split('|')[1];
    for (const match of first.matchAll(/`([A-Z_]+)`/g)) codes.add(match[1]);
  }
  if (codes.size === 0) problems.push('api-contract §Errors: no codes found');
  return [...codes];
}

const flatKeys = (obj, prefix = '') =>
  Object.entries(obj).flatMap(([k, v]) => (typeof v === 'object' ? flatKeys(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
const pluralBase = (key) => key.replace(/_(zero|one|two|few|many|other)$/, '');

const { errors, screens } = fromUiSpec();
const result = {};
for (const lang of ['ar', 'en']) {
  result[lang] = { ...fromPrototype(lang), ...screens[lang], errors: errors[lang] };
}
const keysOf = (lang) => new Set(flatKeys(result[lang]).map(pluralBase));
for (const [a, b] of [['ar', 'en'], ['en', 'ar']]) {
  const other = keysOf(b);
  for (const key of keysOf(a)) if (!other.has(key)) problems.push(`key "${key}" exists in ${a} but not in ${b}`);
}
for (const lang of ['ar', 'en']) {
  const codes = apiCodes();
  for (const code of [...codes, ...NON_API_KEYS]) {
    const key = BY_STATUS[code] ?? code;
    if (!(key in result[lang].errors)) problems.push(`no ${lang} message for error "${code}" (ui-spec §6 → errors.${key})`);
  }
  for (const code of Object.keys(BY_STATUS)) {
    if (!codes.includes(code)) problems.push(`BY_STATUS lists "${code}", which is not in api-contract §Errors`);
  }
}
if (problems.length) {
  console.error(`extract-strings: FAIL\n- ${problems.join('\n- ')}`);
  process.exit(1);
}

// ---------- 4. write / check ----------
const sortDeep = (obj) =>
  Object.fromEntries(Object.keys(obj).sort().map((k) => [k, typeof obj[k] === 'object' ? sortDeep(obj[k]) : obj[k]]));
let stale = false;
for (const lang of ['ar', 'en']) {
  const json = `${JSON.stringify(sortDeep(result[lang]), null, 2)}\n`;
  if (process.argv.includes('--check')) {
    let current = '';
    try {
      current = readFileSync(out(lang), 'utf8').replace(/\r\n/g, '\n');
    } catch {
      // missing file = stale
    }
    if (current !== json) stale = true;
  } else if (!process.argv.includes('--dry-run')) {
    writeFileSync(out(lang), json);
  }
}
if (stale) {
  console.error('extract-strings: ar.json / en.json are stale — run npm run gen and commit');
  process.exit(1);
}
console.log(`extract-strings: PASS (${flatKeys(result.ar).length} ar / ${flatKeys(result.en).length} en keys; every API error code has a message)`);
