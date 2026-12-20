// SCR-06 / SCR-08 map picker (T-09 part 2): TC-036 — a tap or click places the marker, the coordinates update, the
// keyboard places it too (Enter on the map, "Place marker at map centre"), and every placement asks
// GET /assets/nearby WITHOUT categoryId whether the point is inside the Kingdom; outside shows the §6 text and Save
// stays enabled. Leaflet runs for real in jsdom (zero-size map, centre = start view); drag is covered by the E2E.
import { fireEvent, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import en from '../../shared/lib/i18n/en.json';
import { json, renderRoute, type FakeApi } from './render';

const CATEGORIES = [{ id: 1, nameAr: 'أعمدة الإنارة', nameEn: 'Street lights', assetCount: 0 }];

function fakeApi(inside: (path: string) => boolean = () => true): FakeApi {
  return (path, init) => {
    const method = (init.method ?? 'GET').toUpperCase();
    if (path === '/api/categories') return json(200, CATEGORIES);
    if (path === '/api/config') return json(200, { tileUrl: 'https://tiles.example/{z}/{x}/{y}.png' });
    if (path.startsWith('/api/assets/nearby')) return json(200, { insideKsa: inside(path), nearby: [] });
    if (path === '/api/assets' && method === 'POST') {
      return json(201, { id: 31, assetNumber: 'AST-000031', name: 'Lamp 9', category: CATEGORIES[0], status: 'GOOD', lat: 24.7136, lng: 46.6753,
        notes: null, registeredAt: '2026-12-20T09:00:00Z', updatedAt: '2026-12-20T09:00:00Z', hasPhoto: false, version: 1 });
    }
    return undefined;
  };
}

const map = () => screen.getByLabelText(en.tapMap);
// The picker's inside-KSA check only (no categoryId): the same-category check of T-10 runs on edit load by Q4.
const nearbyCalls = (calls: { path: string }[]) => calls.filter((c) => c.path.startsWith('/api/assets/nearby') && !c.path.includes('categoryId='));

describe('TC-036 map picker', () => {
  it('TC036_before_any_placement_the_hint_shows_and_no_coordinates', async () => {
    renderRoute('/assets/new', 'en', { api: fakeApi() });
    await screen.findByLabelText(en.tapMap);
    expect(screen.getByText(en.tapMap, { selector: '.hint' })).toBeInTheDocument();
    expect(document.querySelector('.coords')).toHaveTextContent('');
  });

  it('TC036_the_centre_button_places_the_marker_updates_the_coordinates_and_asks_nearby_without_a_category', async () => {
    const user = userEvent.setup();
    const { calls } = renderRoute('/assets/new', 'en', { api: fakeApi() });
    await screen.findByLabelText(en.tapMap);

    await user.click(screen.getByRole('button', { name: en.placeCenter }));

    await waitFor(() => expect(document.querySelector('.coords')).toHaveTextContent('24.713600, 46.675300'));
    expect(document.querySelector('.pick-marker')).not.toBeNull();
    expect(screen.queryByText(en.tapMap, { selector: '.hint' })).toBeNull();
    await waitFor(() => expect(nearbyCalls(calls)).toHaveLength(1));
    expect(nearbyCalls(calls)[0]!.path).toBe('/api/assets/nearby?lat=24.7136&lng=46.6753');
    expect(screen.queryByText(en.errors.OUTSIDE_KSA)).toBeNull();
  });

  it('TC036_Enter_on_the_focused_map_places_the_marker_at_the_centre', async () => {
    const user = userEvent.setup();
    renderRoute('/assets/new', 'en', { api: fakeApi() });
    await screen.findByLabelText(en.tapMap);

    map().focus();
    await user.keyboard('{Enter}');

    await waitFor(() => expect(document.querySelector('.coords')).toHaveTextContent('24.713600, 46.675300'));
  });

  it('TC036_a_click_on_the_map_places_the_marker_again_and_the_marker_moves', async () => {
    const user = userEvent.setup();
    const { calls } = renderRoute('/assets/new', 'en', { api: fakeApi() });
    await screen.findByLabelText(en.tapMap);
    await user.click(screen.getByRole('button', { name: en.placeCenter }));
    await waitFor(() => expect(document.querySelector('.coords')).toHaveTextContent('24.713600, 46.675300'));

    fireEvent.click(map(), { clientX: 40, clientY: 40 });

    await waitFor(() => expect(nearbyCalls(calls)).toHaveLength(2));
    expect(document.querySelectorAll('.pick-marker')).toHaveLength(1); // moved, not duplicated
    expect(document.querySelector('.coords')).not.toHaveTextContent('24.713600, 46.675300');
  });

  it('TC036_outside_the_Kingdom_shows_the_outside_text_and_Save_stays_enabled', async () => {
    const user = userEvent.setup();
    renderRoute('/assets/new', 'en', { api: fakeApi(() => false) });
    await screen.findByLabelText(en.tapMap);

    await user.click(screen.getByRole('button', { name: en.placeCenter }));

    expect(await screen.findByRole('alert')).toHaveTextContent(en.errors.OUTSIDE_KSA);
    expect(map()).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByRole('button', { name: en.save })).toBeEnabled();
  });

  it('TC036_a_placed_point_clears_the_select_location_message_and_is_sent_on_save', async () => {
    const user = userEvent.setup();
    const { calls, where } = renderRoute('/assets/new', 'en', { api: fakeApi() });
    await user.type(await screen.findByLabelText(new RegExp(en.name)), 'Lamp 9');
    await user.selectOptions(screen.getByLabelText(new RegExp(en.cat)), '1');
    await user.click(screen.getByRole('radio', { name: en.MAINT }));
    await user.click(screen.getByRole('button', { name: en.save }));
    expect(await screen.findByText(en.errors.REQUIRED.location)).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: en.placeCenter }));
    expect(screen.queryByText(en.errors.REQUIRED.location)).toBeNull();
    await user.click(screen.getByRole('button', { name: en.save }));

    await waitFor(() => expect(where()).toBe('/assets/31'));
    const post = calls.find((c) => c.method === 'POST' && c.path === '/api/assets')!.body as FormData;
    expect([post.get('name'), post.get('categoryId'), post.get('status'), post.get('lat'), post.get('lng')])
      .toEqual(['Lamp 9', '1', 'NEEDS_MAINTENANCE', '24.7136', '46.6753']);
  });
  it('TC036_when_the_boundary_check_cannot_run_the_reason_is_shown_and_Save_stays_enabled', async () => {
    const user = userEvent.setup();
    const api = fakeApi();
    renderRoute('/assets/new', 'en', {
      api: (path, init) => (path.startsWith('/api/assets/nearby') ? new Response(null, { status: 500 }) : api(path, init)),
    });
    await screen.findByLabelText(en.tapMap);

    await user.click(screen.getByRole('button', { name: en.placeCenter }));

    expect(await screen.findByRole('alert')).toHaveTextContent(en.errors.http500);
    expect(screen.getByRole('button', { name: en.save })).toBeEnabled();
  });

  it('TC036_edit_opens_on_the_saved_point_with_its_marker_and_does_not_re_check_it', async () => {
    const api = fakeApi();
    const { calls } = renderRoute('/assets/7/edit', 'en', {
      api: (path, init) => path === '/api/assets/7'
        ? json(200, { id: 7, assetNumber: 'AST-000007', name: 'Lamp 7', category: CATEGORIES[0], status: 'OUT_OF_SERVICE', lat: 24.5, lng: 46.5,
            notes: null, registeredAt: '2026-12-01T09:00:00Z', updatedAt: '2026-12-01T09:00:00Z', hasPhoto: false, version: 1 })
        : api(path, init),
    });
    await screen.findByDisplayValue('Lamp 7');

    expect(document.querySelector('.coords')).toHaveTextContent('24.500000, 46.500000');
    expect(document.querySelector('.pick-marker')).not.toBeNull();
    expect(screen.getByRole('radio', { name: en.OUT })).toBeChecked();
    expect(document.querySelector('.pick-marker')).toHaveAttribute('aria-label', en.location); // axe aria-command-name
    expect(nearbyCalls(calls)).toHaveLength(0);
  });
});
