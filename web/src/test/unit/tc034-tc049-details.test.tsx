// SCR-05 asset details and SCR-07 archive dialog (T-11 part 2): TC-034 (photo or "no photo"), TC-046 (delete dialog
// names the asset; confirm archives and returns to the list with a toast; failure keeps the dialog open), TC-048 (an
// archived or unknown asset opens the 404 page), TC-049 (fields; Viewer sees no actions), TC-065 (markup shown as
// text on the details page, the dialog and the toasts). The fake API stands in for /api/assets, /api/categories and
// /api/config.
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import en from '../../shared/lib/i18n/en.json';
import { json, noContent, problem, renderRoute, VIEWER, type Call, type FakeApi } from './render';

const CATEGORIES = [
  { id: 1, nameAr: 'أعمدة الإنارة', nameEn: 'Street lights', assetCount: 12 },
  { id: 2, nameAr: 'الأشجار', nameEn: 'Trees', assetCount: 0 },
];
const ASSET = {
  id: 7, assetNumber: 'AST-000007', name: 'Lamp 7', category: CATEGORIES[0], status: 'NEEDS_MAINTENANCE', lat: 24.7136, lng: 46.6753,
  notes: 'Near the gate', registeredAt: '2026-12-01T09:00:00Z', updatedAt: '2026-12-02T09:00:00Z', hasPhoto: true, version: 3,
};

function fakeDetails(options: { asset?: unknown; status?: number; del?: () => Response } = {}): FakeApi {
  return (path, init) => {
    const method = (init.method ?? 'GET').toUpperCase();
    if (path === '/api/config') return json(200, { tileUrl: 'https://tiles.test/{z}/{x}/{y}.png' });
    if (path === '/api/categories') return json(200, CATEGORIES);
    if (path === '/api/assets' || path.startsWith('/api/assets?')) return json(200, { items: [], total: 0, page: 1 });
    if (path === '/api/assets/7' && method === 'GET') {
      return options.status ? problem(options.status, 'INVALID_VALUE') : json(200, options.asset ?? ASSET);
    }
    if (path === '/api/assets/7' && method === 'DELETE') return options.del?.() ?? noContent();
    if (path === '/api/assets/7' && method === 'PUT') return json(200, { ...ASSET, version: 4 });
    return undefined;
  };
}

const deletes = (calls: Call[]) => calls.filter((c) => c.method === 'DELETE' && c.path === '/api/assets/7');

async function openDetails(api: FakeApi, me: typeof VIEWER | undefined = undefined) {
  const view = renderRoute('/assets/7', 'en', { api, ...(me ? { me } : {}) });
  await screen.findByRole('heading', { level: 1, name: 'Lamp 7' });
  return view;
}

afterEach(() => {
  vi.restoreAllMocks();
});

describe('TC-034 details: the photo or "no photo"', () => {
  it('TC034_details_shows_the_saved_photo_with_its_version_so_a_replaced_photo_is_not_served_from_cache', async () => {
    await openDetails(fakeDetails());

    expect(screen.getByRole('img', { name: en.photo })).toHaveAttribute('src', '/api/assets/7/photo?v=3');
  });

  it('TC034_details_shows_no_photo_text_and_no_image_when_the_asset_has_none', async () => {
    await openDetails(fakeDetails({ asset: { ...ASSET, hasPhoto: false } }));

    expect(screen.getByText(en.noPhoto)).toBeInTheDocument();
    expect(screen.queryByRole('img', { name: en.photo })).not.toBeInTheDocument();
  });
});

describe('TC-049 details fields and actions', () => {
  it('TC049_admin_sees_the_fields_and_the_edit_and_delete_actions', async () => {
    await openDetails(fakeDetails());

    expect(screen.getByText('AST-000007', { selector: 'dd' })).toBeInTheDocument();
    expect(screen.getByText('Street lights')).toBeInTheDocument();
    expect(screen.getByText('01/12/2026')).toBeInTheDocument(); // DD/MM/YYYY, Riyadh calendar day (TC-064)
    expect(screen.getByText('Near the gate')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: en.edit })).toHaveAttribute('href', '/assets/7/edit');
    expect(screen.getByRole('button', { name: en.del })).toBeInTheDocument();
  });

  it('TC049_viewer_sees_the_fields_and_no_actions', async () => {
    await openDetails(fakeDetails(), VIEWER);

    expect(screen.getByText('Street lights')).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: en.edit })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: en.del })).not.toBeInTheDocument();
  });

  it('TC049_copy_button_copies_the_number_and_confirms_with_a_toast', async () => {
    const user = userEvent.setup();
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });
    await openDetails(fakeDetails());

    await user.click(screen.getByRole('button', { name: en.copy }));

    expect(writeText).toHaveBeenCalledWith('AST-000007');
    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent(en.copied));
  });
});

describe('TC-046 delete dialog (SCR-07)', () => {
  it('TC046_dialog_names_the_asset_and_archives_nothing_until_confirmed', async () => {
    const user = userEvent.setup();
    const { calls } = await openDetails(fakeDetails());

    await user.click(screen.getByRole('button', { name: en.del }));

    const dialog = screen.getByRole('dialog', { name: en.delQ });
    expect(within(dialog).getByText('Lamp 7')).toBeInTheDocument();
    expect(within(dialog).getByText('AST-000007')).toBeInTheDocument();
    expect(deletes(calls)).toHaveLength(0);
  });

  it('TC046_confirm_archives_with_the_version_then_returns_to_the_list_with_the_deleted_toast', async () => {
    const user = userEvent.setup();
    const { calls, where } = await openDetails(fakeDetails());

    await user.click(screen.getByRole('button', { name: en.del }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: en.del }));

    await waitFor(() => expect(where()).toBe('/assets'));
    expect(deletes(calls)).toHaveLength(1);
    expect(deletes(calls)[0]!.headers.get('If-Match')).toBe('3');
    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('Asset AST-000007 deleted'));
  });

  it('TC046_a_failed_archive_keeps_the_dialog_open_and_says_could_not_delete', async () => {
    const user = userEvent.setup();
    const { where } = await openDetails(fakeDetails({ del: () => problem(500, 'INTERNAL_ERROR') }));

    await user.click(screen.getByRole('button', { name: en.del }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: en.del }));

    const alert = await within(screen.getByRole('dialog')).findByRole('alert');
    expect(alert).toHaveTextContent('Could not delete asset. Please try again later.');
    expect(where()).toBe('/assets/7');
  });

  it('TC046_a_stale_archive_shows_the_conflict_text_and_keeps_the_asset', async () => {
    const user = userEvent.setup();
    const { where } = await openDetails(fakeDetails({ del: () => problem(409, 'CONFLICT') }));

    await user.click(screen.getByRole('button', { name: en.del }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: en.del }));

    expect(await within(screen.getByRole('dialog')).findByRole('alert')).toHaveTextContent(en.errors.CONFLICT);
    expect(where()).toBe('/assets/7');
  });
});

describe('TC-048 archived or unknown asset on the details page', () => {
  it('TC048_an_archived_or_unknown_asset_opens_the_404_page_with_a_link_to_the_list', async () => {
    renderRoute('/assets/7', 'en', { api: fakeDetails({ status: 404 }) });

    expect(await screen.findByText(en.notFound)).toBeInTheDocument();
    expect(within(screen.getByRole('main')).getByRole('link', { name: en.assets })).toHaveAttribute('href', '/assets');
  });
});

describe('TC-065 user text on the details page, dialog and toasts', () => {
  it('TC065_name_and_notes_with_markup_are_shown_as_text_in_the_page_and_the_dialog', async () => {
    const user = userEvent.setup();
    const hostile = { ...ASSET, name: '<img src=x onerror=alert(1)>', notes: '<script>alert(2)</script>' };
    renderRoute('/assets/7', 'en', { api: fakeDetails({ asset: hostile }) });
    await screen.findByRole('heading', { level: 1, name: '<img src=x onerror=alert(1)>' });

    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('<img src=x onerror=alert(1)>');
    expect(screen.getByText('<script>alert(2)</script>')).toBeInTheDocument();
    expect(document.querySelector('img[src="x"]')).toBeNull();

    await user.click(screen.getByRole('button', { name: en.del }));
    const dialog = screen.getByRole('dialog');
    expect(within(dialog).getByText('<img src=x onerror=alert(1)>')).toBeInTheDocument();
    expect(document.querySelector('dialog img[src="x"]')).toBeNull();
  });

  it('TC065_saved_toast_with_markup_in_the_name_is_shown_as_text', async () => {
    const hostile = '<img src=x onerror=alert(1)>';
    const view = renderRoute('/assets/7', 'en', { api: fakeDetails({ asset: { ...ASSET, name: hostile } }) });
    await screen.findByRole('heading', { level: 1, name: hostile });

    await view.router.navigate('/assets/7', { state: { toast: { key: 'saved', n: 'AST-000007' } } });

    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('Asset AST-000007 saved'));
    expect(document.querySelector('.toast-region img[src="x"]')).toBeNull();
  });

  it('TC034_saving_an_edit_hands_the_saved_toast_to_the_details_page', async () => {
    const user = userEvent.setup();
    const view = renderRoute('/assets/7/edit', 'en', { api: fakeDetails() });
    await screen.findByDisplayValue('Lamp 7');

    await user.click(screen.getByRole('button', { name: en.save }));

    await waitFor(() => expect(view.where()).toBe('/assets/7'));
    expect(view.router.state.location.state).toEqual({ toast: { key: 'saved', n: 'AST-000007' } });
    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('Asset AST-000007 saved'));
  });

  it('TC065_saved_toast_after_a_save_names_the_asset_as_text', async () => {
    const view = await openDetails(fakeDetails());

    await view.router.navigate('/assets/7', { state: { toast: { key: 'saved', n: 'AST-000007' } } });

    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('Asset AST-000007 saved'));
  });
});
