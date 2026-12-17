// SCR-09 Categories (T-06 part 3): TC-020 add with both names / REQUIRED under the field, TC-021 name taken shown
// under the field the server names, TC-022 edit, TC-023 delete refused (disabled with its reason; archived-only use
// → CATEGORY_IN_USE with count in the dialog), TC-024 delete unused. The fake API stands in for /api/categories.
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import ar from '../../shared/lib/i18n/ar.json';
import en from '../../shared/lib/i18n/en.json';
import { json, noContent, renderRoute, type FakeApi } from './render';

type Row = { id: number; nameAr: string; nameEn: string; assetCount: number };

const fieldProblem = (status: number, errors: Record<string, string[]>) =>
  new Response(JSON.stringify({ status, code: Object.values(errors)[0]![0], errors }), {
    status, headers: { 'Content-Type': 'application/problem+json' },
  });

/** An in-memory /api/categories; `answer` may override a write (return undefined to let the store handle it). */
function fakeCategories(rows: Row[], answer?: (method: string, path: string, body: unknown) => Response | undefined): FakeApi {
  let next = 100;
  return (path, init) => {
    if (!path.startsWith('/api/categories')) return undefined;
    const method = (init.method ?? 'GET').toUpperCase();
    const body = typeof init.body === 'string' ? JSON.parse(init.body) : undefined;
    const override = answer?.(method, path, body);
    if (override) return override;
    const id = Number(path.split('/')[3]);
    if (method === 'GET') return json(200, rows);
    if (method === 'POST') {
      const row = { id: next++, nameAr: body.nameAr.trim(), nameEn: body.nameEn.trim(), assetCount: 0 };
      rows.push(row);
      return json(201, row);
    }
    const index = rows.findIndex((r) => r.id === id);
    if (method === 'PUT') {
      rows[index] = { ...rows[index]!, nameAr: body.nameAr, nameEn: body.nameEn };
      return json(200, rows[index]);
    }
    rows.splice(index, 1);
    return noContent();
  };
}

const seed = (): Row[] => [
  { id: 1, nameAr: 'أعمدة الإنارة', nameEn: 'Street lights', assetCount: 12 },
  { id: 2, nameAr: 'الأشجار', nameEn: 'Trees', assetCount: 0 },
];

describe('SCR-09 categories', () => {
  it('TC024_table_lists_both_names_and_active_counts_in_the_ui_digits', async () => {
    renderRoute('/categories', 'ar', { api: fakeCategories(seed()) });
    const row = (await screen.findByText('Street lights')).closest('tr')!;
    expect(within(row).getByText('أعمدة الإنارة').tagName).toBe('BDI');
    expect(within(row).getByText('١٢')).toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 1, name: ar.categories })).toBeInTheDocument();
    expect(document.title).toBe(`${ar.categories} · ${ar.app}`);
  });

  it('TC020_add_with_both_names_saves_shows_the_toast_and_the_new_row', async () => {
    const user = userEvent.setup();
    const r = renderRoute('/categories', 'en', { api: fakeCategories(seed()) });
    await user.click(await screen.findByRole('button', { name: en.addCat }));
    const dialog = screen.getByRole('dialog', { name: en.addCat });
    expect(within(dialog).getByRole('textbox', { name: en.nameAr })).toHaveFocus();
    await user.type(within(dialog).getByRole('textbox', { name: en.nameAr }), 'لوحات');
    await user.type(within(dialog).getByRole('textbox', { name: en.nameEn }), 'Boards{Enter}'); // Enter = primary (ui-spec §13)

    expect(await screen.findByRole('status')).toHaveTextContent(en.catSaved);
    expect(await screen.findByText('Boards')).toBeInTheDocument();
    expect(screen.queryByRole('dialog')).toBeNull();
    const post = r.calls.find((c) => c.method === 'POST' && c.path === '/api/categories')!;
    expect(post.body).toEqual({ nameAr: 'لوحات', nameEn: 'Boards' });
    expect(post.headers.get('X-XSRF-TOKEN')).toBe('token-1');
  });

  it('TC020_missing_name_shows_required_under_that_field_and_focuses_it', async () => {
    const user = userEvent.setup();
    renderRoute('/categories', 'en', {
      api: fakeCategories(seed(), (method, _path, body) =>
        method === 'POST' && !(body as Row).nameEn.trim() ? fieldProblem(400, { nameEn: ['REQUIRED'] }) : undefined),
    });
    await user.click(await screen.findByRole('button', { name: en.addCat }));
    const dialog = screen.getByRole('dialog');
    await user.type(within(dialog).getByRole('textbox', { name: en.nameAr }), 'لوحات');
    await user.click(within(dialog).getByRole('button', { name: en.saveC }));

    const nameEn = within(dialog).getByRole('textbox', { name: en.nameEn });
    await waitFor(() => expect(nameEn).toHaveAttribute('aria-invalid', 'true'));
    expect(nameEn).toHaveAccessibleDescription(en.errors.REQUIRED.general);
    expect(nameEn).toHaveFocus();
    expect(within(dialog).getByRole('textbox', { name: en.nameAr })).not.toHaveAttribute('aria-invalid');
  });

  it('TC020_too_long_name_shows_the_name_length_message', async () => {
    const user = userEvent.setup();
    renderRoute('/categories', 'ar', {
      api: fakeCategories(seed(), (method) => (method === 'POST' ? fieldProblem(400, { nameAr: ['MAX_LENGTH'] }) : undefined)),
    });
    await user.click(await screen.findByRole('button', { name: ar.addCat }));
    const dialog = screen.getByRole('dialog');
    await user.type(within(dialog).getByRole('textbox', { name: ar.nameEn }), 'x{Enter}');
    await waitFor(() => expect(within(dialog).getByRole('textbox', { name: ar.nameAr })).toHaveAccessibleDescription(ar.errors.MAX_LENGTH.name));
  });

  it('TC021_name_taken_is_shown_under_each_field_the_server_names', async () => {
    const user = userEvent.setup();
    const rows = seed();
    renderRoute('/categories', 'en', {
      api: fakeCategories(rows, (method) =>
        method === 'POST' ? fieldProblem(409, { nameAr: ['CATEGORY_NAME_TAKEN'], nameEn: ['CATEGORY_NAME_TAKEN'] }) : undefined),
    });
    await user.click(await screen.findByRole('button', { name: en.addCat }));
    const dialog = screen.getByRole('dialog');
    await user.type(within(dialog).getByRole('textbox', { name: en.nameAr }), 'اشجار');
    await user.type(within(dialog).getByRole('textbox', { name: en.nameEn }), 'TREES{Enter}');

    await waitFor(() => expect(within(dialog).getByRole('textbox', { name: en.nameAr })).toHaveAccessibleDescription(en.errors.CATEGORY_NAME_TAKEN));
    expect(within(dialog).getByRole('textbox', { name: en.nameEn })).toHaveAccessibleDescription(en.errors.CATEGORY_NAME_TAKEN);
    expect(within(dialog).getByRole('textbox', { name: en.nameAr })).toHaveFocus();
    expect(rows).toHaveLength(2);
  });

  it('TC022_edit_opens_with_the_names_and_saves_the_rename', async () => {
    const user = userEvent.setup();
    const r = renderRoute('/categories', 'en', { api: fakeCategories(seed()) });
    const edit = await screen.findByRole('button', { name: `${en.edit}: Trees` });
    await user.click(edit);
    const dialog = screen.getByRole('dialog', { name: en.editCat });
    expect(within(dialog).getByRole('textbox', { name: en.nameAr })).toHaveValue('الأشجار');
    expect(within(dialog).getByRole('textbox', { name: en.nameAr })).toHaveAttribute('dir', 'rtl');
    expect(within(dialog).getByRole('textbox', { name: en.nameEn })).toHaveAttribute('dir', 'ltr');
    await user.clear(within(dialog).getByRole('textbox', { name: en.nameEn }));
    await user.type(within(dialog).getByRole('textbox', { name: en.nameEn }), 'Palm trees{Enter}');

    expect(await screen.findByText('Palm trees')).toBeInTheDocument();
    expect(r.calls.find((c) => c.method === 'PUT')).toMatchObject({ path: '/api/categories/2', body: { nameAr: 'الأشجار', nameEn: 'Palm trees' } });
    await waitFor(() => expect(screen.getByRole('button', { name: `${en.edit}: Palm trees` })).toHaveFocus()); // RV-AR-02
  });

  it('TC022_cancel_and_escape_close_without_saving_and_return_focus', async () => {
    const user = userEvent.setup();
    const r = renderRoute('/categories', 'en', { api: fakeCategories(seed()) });
    const add = await screen.findByRole('button', { name: en.addCat });
    await user.click(add);
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: en.cancel }));
    expect(screen.queryByRole('dialog')).toBeNull();
    await waitFor(() => expect(add).toHaveFocus());

    await user.click(add);
    screen.getByRole('dialog', { hidden: true }).dispatchEvent(new Event('cancel', { cancelable: true })); // Esc
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
    expect(r.calls.filter((c) => c.method !== 'GET')).toEqual([]);
  });

  it('TC023_delete_is_disabled_while_active_assets_use_it_with_the_reason', async () => {
    renderRoute('/categories', 'ar', { api: fakeCategories(seed()) });
    const remove = await screen.findByRole('button', { name: `${ar.del}: أعمدة الإنارة` });
    expect(remove).toBeDisabled();
    expect(remove).toHaveAccessibleDescription('لا يمكن حذف التصنيف لارتباطه بـ ١٢ أصلًا');
    expect(screen.getByRole('button', { name: `${ar.del}: الأشجار` })).toBeEnabled();
  });

  it('TC023_delete_refused_for_archived_use_keeps_the_dialog_with_the_count', async () => {
    const user = userEvent.setup();
    const rows = seed();
    renderRoute('/categories', 'en', {
      api: fakeCategories(rows, (method) =>
        method === 'DELETE'
          ? new Response(JSON.stringify({ status: 409, code: 'CATEGORY_IN_USE', count: 2 }), { status: 409, headers: { 'Content-Type': 'application/problem+json' } })
          : undefined),
    });
    await user.click(await screen.findByRole('button', { name: `${en.del}: Trees` }));
    const dialog = screen.getByRole('dialog', { name: en.delCatQ });
    expect(within(dialog).getByRole('button', { name: en.del })).toHaveFocus(); // Enter = confirm
    await user.keyboard('{Enter}');

    expect(await within(dialog).findByRole('alert')).toHaveTextContent('Cannot delete: used by 2 assets');
    expect(screen.getByRole('dialog')).toBeInTheDocument();
    expect(rows).toHaveLength(2);
  });

  it('TC024_delete_unused_confirms_removes_the_row_and_moves_focus_to_the_heading', async () => {
    const user = userEvent.setup();
    const r = renderRoute('/categories', 'en', { api: fakeCategories(seed()) });
    await user.click(await screen.findByRole('button', { name: `${en.del}: Trees` }));
    const dialog = screen.getByRole('dialog', { name: en.delCatQ });
    expect(within(dialog).getByText('Trees').tagName).toBe('BDI');
    await user.click(within(dialog).getByRole('button', { name: en.del }));

    await waitFor(() => expect(screen.queryByText('Trees')).toBeNull());
    expect(screen.queryByRole('dialog')).toBeNull();
    expect(r.calls.find((c) => c.method === 'DELETE')?.path).toBe('/api/categories/2');
    await waitFor(() => expect(screen.getByRole('heading', { level: 1 })).toHaveFocus());
  });

  it('TC024_list_error_shows_retry', async () => {
    renderRoute('/categories', 'en', { api: (path) => (path === '/api/categories' ? json(500, { status: 500, code: 'INTERNAL_ERROR' }) : undefined) });
    expect(await screen.findByRole('alert', {}, { timeout: 4000 })).toHaveTextContent(en.errors.http500); // 5xx retried once
    expect(screen.getByRole('button', { name: en.errors.retry })).toBeInTheDocument();
  });
});
