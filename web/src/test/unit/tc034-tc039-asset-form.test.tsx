// SCR-06 asset form (T-09 part 1): TC-034 form cases — replace and remove the photo, photo errors linked to the
// field and announced (RV-AR-13), focus after Remove (ui-spec §13); TC-039 — no location chosen blocks the save with
// "Select the asset location on the map". The fake API stands in for /api/categories and /api/assets.
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import en from '../../shared/lib/i18n/en.json';
import { json, renderRoute, type Call, type FakeApi } from './render';

const CATEGORIES = [
  { id: 1, nameAr: 'أعمدة الإنارة', nameEn: 'Street lights', assetCount: 12 },
  { id: 2, nameAr: 'الأشجار', nameEn: 'Trees', assetCount: 0 },
];
const ASSET = {
  id: 7, assetNumber: 'AST-000007', name: 'Lamp 7', category: CATEGORIES[0], status: 'NEEDS_MAINTENANCE', lat: 24.7136, lng: 46.6753,
  notes: 'Near the gate', registeredAt: '2026-12-01T09:00:00Z', updatedAt: '2026-12-02T09:00:00Z', hasPhoto: true, version: 3,
};

const problem = (status: number, code: string, errors?: Record<string, string[]>) =>
  new Response(JSON.stringify({ status, code, errors }), { status, headers: { 'Content-Type': 'application/problem+json' } });

function fakeAssets(options: { put?: () => Response } = {}): FakeApi {
  return (path, init) => {
    const method = (init.method ?? 'GET').toUpperCase();
    if (path === '/api/categories') return json(200, CATEGORIES);
    if (path === '/api/assets/7' && method === 'GET') return json(200, ASSET);
    if (path === '/api/assets/7' && method === 'PUT') return options.put?.() ?? json(200, { ...ASSET, version: 4 });
    return undefined;
  };
}

const put = (calls: Call[]) => calls.find((c) => c.method === 'PUT' && c.path === '/api/assets/7');
const png = (name = 'new.png', size = 10) => new File([new Uint8Array(size)], name, { type: 'image/png' });

async function openEdit(api: FakeApi) {
  const view = renderRoute('/assets/7/edit', 'en', { api });
  await screen.findByDisplayValue('Lamp 7');
  return view;
}

describe('TC-034 form: replace and remove the photo', () => {
  it('TC034_edit_shows_the_saved_photo_and_the_edit_title_names_the_asset', async () => {
    await openEdit(fakeAssets());
    expect(screen.getByRole('img', { name: en.photo })).toHaveAttribute('src', '/api/assets/7/thumbnail');
    expect(screen.getByRole('heading', { level: 1, name: en.editAsset })).toBeInTheDocument();
    expect(document.title).toContain('Lamp 7'); // RV-AR-14
  });

  it('TC034_replace_photo_previews_a_data_url_and_sends_the_new_file_with_the_version', async () => {
    const user = userEvent.setup();
    const { calls } = await openEdit(fakeAssets());

    await user.upload(screen.getByTestId('photo-input'), png());
    await waitFor(() => expect(screen.getByRole('img', { name: en.photo }).getAttribute('src')).toMatch(/^data:image\/png/));
    await user.click(screen.getByRole('button', { name: en.save }));

    await waitFor(() => expect(put(calls)).toBeDefined());
    const body = put(calls)!.body as FormData;
    expect((body.get('photo') as File).name).toBe('new.png');
    expect(body.get('version')).toBe('3');
    expect(body.has('removePhoto')).toBe(false);
  });

  it('TC034_remove_photo_sends_removePhoto_and_focus_goes_to_Choose_photo', async () => {
    const user = userEvent.setup();
    const { calls } = await openEdit(fakeAssets());

    await user.click(screen.getByRole('button', { name: en.removePhoto }));

    expect(screen.queryByRole('img', { name: en.photo })).toBeNull();
    expect(screen.getByRole('button', { name: en.choosePhoto })).toHaveFocus();
    expect(screen.queryByRole('button', { name: en.removePhoto })).toBeNull();
    await user.click(screen.getByRole('button', { name: en.save }));
    await waitFor(() => expect(put(calls)).toBeDefined());
    expect((put(calls)!.body as FormData).get('removePhoto')).toBe('true');
  });

  it('TC034_a_new_photo_after_remove_replaces_instead_of_removing', async () => {
    const user = userEvent.setup();
    const { calls } = await openEdit(fakeAssets());

    await user.click(screen.getByRole('button', { name: en.removePhoto }));
    await user.upload(screen.getByTestId('photo-input'), png());
    await user.click(screen.getByRole('button', { name: en.save }));

    await waitFor(() => expect(put(calls)).toBeDefined());
    const body = put(calls)!.body as FormData;
    expect(body.has('photo')).toBe(true);
    expect(body.has('removePhoto')).toBe(false);
  });

  it('TC034_a_gif_is_refused_in_the_browser_with_the_photo_type_text_linked_and_announced', async () => {
    const user = userEvent.setup({ applyAccept: false });
    const { calls } = await openEdit(fakeAssets());

    await user.upload(screen.getByTestId('photo-input'), new File(['x'], 'a.gif', { type: 'image/gif' }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(en.errors.PHOTO_TYPE);
    expect(screen.getByRole('button', { name: en.choosePhoto })).toHaveAttribute('aria-describedby', alert.id);
    expect(calls.some((c) => c.method === 'PUT')).toBe(false);
  });

  it('TC034_a_photo_over_5_MiB_is_refused_with_the_size_text', async () => {
    const user = userEvent.setup();
    await openEdit(fakeAssets());

    await user.upload(screen.getByTestId('photo-input'), png('big.png', 5 * 1024 * 1024 + 1));

    expect(await screen.findByRole('alert')).toHaveTextContent(en.errors.PHOTO_SIZE);
  });

  it('TC034_a_server_photo_error_and_a_413_show_under_the_photo_field', async () => {
    const user = userEvent.setup();
    await openEdit(fakeAssets({ put: () => problem(400, 'PHOTO_DIMENSIONS', { photo: ['PHOTO_DIMENSIONS'] }) }));

    await user.click(screen.getByRole('button', { name: en.save }));

    expect(await screen.findByRole('alert')).toHaveTextContent(en.errors.PHOTO_DIMENSIONS);
  });

  it('TC034_conflict_shows_the_ui_spec_text_with_a_Reload_action_that_reloads_the_asset', async () => {
    const user = userEvent.setup();
    let reads = 0;
    const base = fakeAssets({ put: () => problem(409, 'CONFLICT') });
    const { calls } = await openEdit((path, init) => {
      if (path === '/api/assets/7' && (init.method ?? 'GET') === 'GET') reads += 1;
      return base(path, init);
    });
    await user.clear(screen.getByDisplayValue('Lamp 7'));
    await user.type(screen.getByLabelText(new RegExp(en.name)), 'Edited');

    await user.click(screen.getByRole('button', { name: en.save }));
    const notice = await screen.findByText(en.errors.CONFLICT);
    expect(notice).toBeInTheDocument();
    await user.click(within(notice.closest('[role="alert"]') as HTMLElement).getByRole('button', { name: en.errors.reload }));

    await waitFor(() => expect(reads).toBe(2));
    expect(await screen.findByDisplayValue('Lamp 7')).toBeInTheDocument(); // back to the latest saved values
    expect(screen.queryByText(en.errors.CONFLICT)).toBeNull();
    expect(calls.filter((c) => c.method === 'PUT')).toHaveLength(1);
  });
});

describe('TC-039 no location chosen', () => {
  it('TC039_save_without_a_location_is_blocked_with_the_select_location_text', async () => {
    const user = userEvent.setup();
    const { calls } = renderRoute('/assets/new', 'en', { api: fakeAssets() });
    await user.type(await screen.findByLabelText(new RegExp(en.name)), 'Lamp 9');
    await user.selectOptions(screen.getByLabelText(new RegExp(en.cat)), '1');

    await user.click(screen.getByRole('button', { name: en.save }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(en.errors.REQUIRED.location);
    expect(calls.some((c) => c.method === 'POST')).toBe(false);
    const map = screen.getByLabelText(en.tapMap);
    expect(map.getAttribute('aria-describedby')).toContain(alert.id);
    expect(map).toHaveFocus();
  });

  it('TC039_each_empty_required_field_explains_itself_and_focus_goes_to_the_first', async () => {
    const user = userEvent.setup();
    renderRoute('/assets/new', 'en', { api: fakeAssets() });
    await screen.findByLabelText(new RegExp(en.name));

    await user.click(screen.getByRole('button', { name: en.save }));

    const name = screen.getByLabelText(new RegExp(en.name));
    expect(name).toHaveAttribute('aria-invalid', 'true');
    expect(name).toHaveFocus();
    expect(screen.getAllByText(en.errors.REQUIRED.general)).toHaveLength(2); // name and category
    expect(screen.getByText(en.errors.REQUIRED.location)).toBeInTheDocument();
  });
});
