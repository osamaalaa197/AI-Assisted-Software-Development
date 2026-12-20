// SCR-08 proximity panel inside the asset form (T-10 part 2): the states of the panel and what the edit form asks.
// TC-040 (UI): the list shows number, name and distance, the neighbour is highlighted on the map, and "Open" opens in a
// new tab with the new-tab text in its accessible name; the list is capped at 20 and says so. TC-041: the warning never
// disables Save. TC-045: an edit asks with excludeId=its own id and the category; no location → no check (T-10 Q4).
// Leaflet runs for real in jsdom (as in TC-036); the E2E covers the browser and the CI stack.
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import en from '../../shared/lib/i18n/en.json';
import { json, renderRoute, type Call, type FakeApi } from './render';

const CATEGORIES = [{ id: 1, nameAr: 'أعمدة الإنارة', nameEn: 'Street lights', assetCount: 0 }];
const SUBJECT = {
  id: 7, assetNumber: 'AST-000007', name: 'Lamp 7', category: CATEGORIES[0], status: 'GOOD', lat: 24.5, lng: 46.5,
  notes: null, registeredAt: '2026-12-01T09:00:00Z', updatedAt: '2026-12-01T09:00:00Z', hasPhoto: false, version: 1,
};
const NEIGHBOUR = { id: 9, assetNumber: 'AST-000009', name: 'Lamp 9', lat: 24.50003, lng: 46.50002, distanceM: 4.2 };

/** The edit form of asset 7 with a fake API; the nearby answer comes from `nearby`, or fails with `fail`. */
function edit(nearby: unknown[] | 'fail', lang: 'en' | 'ar' = 'en') {
  const api: FakeApi = (path) => {
    if (path === '/api/assets/7') return json(200, SUBJECT);
    if (path === '/api/categories') return json(200, CATEGORIES);
    if (path === '/api/config') return json(200, { tileUrl: 'https://tiles.example/{z}/{x}/{y}.png' });
    if (path.startsWith('/api/assets/nearby')) {
      if (nearby === 'fail') return json(500, { status: 500, code: 'INTERNAL_ERROR' });
      if (path.includes('categoryId=')) return json(200, { insideKsa: true, nearby });
      return json(200, { insideKsa: true, nearby: [] });
    }
    return undefined;
  };
  return renderRoute('/assets/7/edit', lang, { api });
}

const proximityCalls = (calls: Call[]) => calls.filter((c) => c.path.startsWith('/api/assets/nearby') && c.path.includes('categoryId='));

describe('TC-040 / TC-041 / TC-045 proximity panel', () => {
  it('TC040_warning_lists_number_name_and_distance_and_highlights_the_neighbour_with_a_new_tab_link', async () => {
    edit([NEIGHBOUR]);
    await screen.findByDisplayValue('Lamp 7');

    await waitFor(() => expect(screen.getByText('AST-000009')).toBeInTheDocument());
    expect(screen.getByText('Lamp 9')).toBeInTheDocument();
    expect(screen.getByText('4.2', { exact: false })).toBeInTheDocument();
    expect(screen.getByText(/assets of the same category within 10 m/)).toBeInTheDocument();
    expect(document.querySelectorAll('#pickmap .near-marker')).toHaveLength(1);
    const link = screen.getByRole('link', { name: /opens in a new tab/ });
    expect(link).toHaveAttribute('target', '_blank');
    expect(link).toHaveAttribute('rel', expect.stringContaining('noopener'));
    expect(link).toHaveAttribute('href', '/assets/9');
  });

  it('TC040_the_list_is_capped_at_20_and_says_so', async () => {
    const twenty = Array.from({ length: 20 }, (_, i) => ({ ...NEIGHBOUR, id: 100 + i, assetNumber: `AST-${100 + i}`, distanceM: 1 + i * 0.4 }));
    edit(twenty);

    await waitFor(() => expect(screen.getByText(en.errors.proxCapped)).toBeInTheDocument());
  });

  it('TC040_no_neighbour_shows_the_green_none_note', async () => {
    edit([]);

    await waitFor(() => expect(screen.getByText(en.proxNone)).toBeInTheDocument());
  });

  it('TC040_a_failed_check_says_so_and_does_not_block_saving', async () => {
    edit('fail');

    await waitFor(() => expect(screen.getByText(en.errors.proxFailed)).toBeInTheDocument());
    expect(screen.getByRole('button', { name: en.save })).toBeEnabled();
  });

  it('TC041_the_warning_never_disables_save', async () => {
    edit([NEIGHBOUR]);

    await waitFor(() => expect(screen.getByText('AST-000009')).toBeInTheDocument());
    expect(screen.getByRole('button', { name: en.save })).toBeEnabled();
  });

  it('TC045_an_edit_asks_with_its_own_id_excluded_and_its_category', async () => {
    const { calls } = edit([NEIGHBOUR]);

    await waitFor(() => expect(proximityCalls(calls)).toHaveLength(1));
    const query = new URL(proximityCalls(calls)[0]!.path, 'http://x').searchParams;
    expect(query.get('excludeId')).toBe('7');
    expect(query.get('categoryId')).toBe('1');
    expect(query.get('lat')).toBe('24.5');
    expect(query.get('lng')).toBe('46.5');
  });

  it('TC045_changing_the_category_reruns_the_check_and_replaces_the_answer', async () => {
    const SECOND = { id: 2, nameAr: 'أشجار', nameEn: 'Trees', assetCount: 0 };
    const api: FakeApi = (path) => {
      if (path === '/api/assets/7') return json(200, SUBJECT);
      if (path === '/api/categories') return json(200, [...CATEGORIES, SECOND]);
      if (path === '/api/config') return json(200, { tileUrl: 'https://tiles.example/{z}/{x}/{y}.png' });
      if (path.startsWith('/api/assets/nearby')) {
        const nearby = path.includes('categoryId=2') ? [] : [NEIGHBOUR];
        return json(200, { insideKsa: true, nearby });
      }
      return undefined;
    };
    const { calls } = renderRoute('/assets/7/edit', 'en', { api });
    await waitFor(() => expect(screen.getByText('AST-000009')).toBeInTheDocument());

    await userEvent.setup().selectOptions(screen.getByRole('combobox', { name: /Category/ }), '2');

    await waitFor(() => expect(screen.getByText(en.proxNone)).toBeInTheDocument());
    expect(screen.queryByText('AST-000009')).toBeNull();
    expect(proximityCalls(calls).some((c) => c.path.includes('categoryId=2'))).toBe(true);
  });

  it('TC045_the_panel_is_hidden_when_the_location_is_missing', async () => {
    const { calls } = renderRoute('/assets/new', 'en', {
      api: (path) => {
        if (path === '/api/categories') return json(200, CATEGORIES);
        if (path === '/api/config') return json(200, { tileUrl: 'https://tiles.example/{z}/{x}/{y}.png' });
        return undefined;
      },
    });
    await screen.findByRole('button', { name: en.save });

    expect(document.querySelector('.prox')).toBeNull();
    expect(proximityCalls(calls)).toHaveLength(0);
  });
});
