// TC-063: first visit Arabic RTL; switch to English LTR, all labels translated; choice persists after reload.
// (Component level here; the browser run with a real reload is in e2e/tc063-language.spec.ts.)
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { act, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import ar from '../../shared/lib/i18n/ar.json';
import en from '../../shared/lib/i18n/en.json';
import { storedLang } from '../../shared/lib/i18n';
import { renderRoute } from './render';

const flat = (obj: object, prefix = ''): string[] =>
  Object.entries(obj).flatMap(([k, v]) => (typeof v === 'object' ? flat(v as object, `${prefix}${k}.`) : [`${prefix}${k}`]));
const base = (key: string) => key.replace(/_(zero|one|two|few|many|other)$/, '');

describe('TC-063 language and direction', () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => vi.restoreAllMocks());

  it('TC063_first_visit_is_Arabic_RTL', async () => {
    renderRoute('/', storedLang());
    expect(await screen.findByRole('heading', { level: 1, name: ar.dashboard })).toBeInTheDocument();
    expect(document.documentElement).toHaveAttribute('lang', 'ar');
    expect(document.documentElement).toHaveAttribute('dir', 'rtl');
  });

  it('TC063_switch_to_English_is_LTR_and_translates_the_shell_labels', async () => {
    renderRoute('/', storedLang());
    await userEvent.click(await screen.findByRole('button', { name: ar.lang }));
    expect(document.documentElement).toHaveAttribute('lang', 'en');
    expect(document.documentElement).toHaveAttribute('dir', 'ltr');
    expect(await screen.findByRole('heading', { level: 1, name: en.dashboard })).toBeInTheDocument();
    const nav = screen.getAllByRole('navigation', { name: en.mainNav })[0]!;
    for (const label of [en.dashboard, en.assets, en.categories, en.users]) expect(nav).toHaveTextContent(label);
    expect(screen.getByRole('button', { name: en.signout })).toBeInTheDocument();
    expect(document.title).toBe(`${en.dashboard} · ${en.app}`);
    // No Arabic letter is left in the English shell except the user's own name (user text, shown as entered)
    // and the language switch, which names the other language in that language («العربية», lang="ar").
    expect(screen.getByRole('button', { name: en.lang })).toHaveAttribute('lang', 'ar');
    const shellText = document.body.textContent!.replace('خالد العتيبي', '').replace('خع', '').replace(en.lang, '');
    expect(shellText).not.toMatch(/[\u0600-\u06FF]/);
  });

  it('TC063_choice_persists_after_reload', async () => {
    const first = renderRoute('/', storedLang());
    await userEvent.click(await screen.findByRole('button', { name: ar.lang }));
    expect(localStorage.getItem('ga_lang')).toBe('en');
    first.unmount();
    renderRoute('/', storedLang()); // a reload reads the stored choice
    expect(await screen.findByRole('heading', { level: 1, name: en.dashboard })).toBeInTheDocument();
    expect(document.documentElement).toHaveAttribute('dir', 'ltr');
  });

  it('TC063_storage_unavailable_still_switches_and_defaults_to_Arabic', async () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('blocked'); });
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('blocked'); });
    expect(storedLang()).toBe('ar');
    renderRoute('/', storedLang());
    await act(async () => userEvent.click(await screen.findByRole('button', { name: ar.lang })));
    expect(document.documentElement).toHaveAttribute('dir', 'ltr');
  });

  it('TC063_every_label_exists_in_both_languages', () => {
    const arKeys = new Set(flat(ar).map(base));
    const enKeys = new Set(flat(en).map(base));
    expect([...arKeys].filter((k) => !enKeys.has(k))).toEqual([]);
    expect([...enKeys].filter((k) => !arKeys.has(k))).toEqual([]);
    for (const value of flat(en)) expect(value).not.toBe('');
  });

  it('TC063_a_missing_message_fails_the_build', () => {
    const script = join(__dirname, '../../../scripts/extract-strings.mjs');
    const spec = readFileSync(join(__dirname, '../../../../docs/02-product-design/ui-spec.md'), 'utf8');
    const withoutRow = spec.split('\n').filter((line) => !line.startsWith('| Outside KSA |')).join('\n');
    const file = join(mkdtempSync(join(tmpdir(), 'ga-')), 'ui-spec.md');
    writeFileSync(file, withoutRow);
    const run = spawnSync(process.execPath, [script, '--dry-run', '--ui-spec', file], { encoding: 'utf8' });
    expect(run.status).toBe(1);
    expect(run.stderr).toContain('OUTSIDE_KSA');
    const ok = spawnSync(process.execPath, [script, '--check'], { encoding: 'utf8' });
    expect(ok.status, ok.stderr).toBe(0);
  });
});
