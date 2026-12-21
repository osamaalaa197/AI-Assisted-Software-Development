// SCR-03 Assets map (T-13 part 2), jsdom with real Leaflet and marker clustering and a fake API:
// TC-050 the map asks /assets/points with the list's URL filters (no page), sets data-ready after the first draw, and
// the List ⇄ Map toggle keeps the filters and adds a history entry; TC-051 distinct marker shapes and a legend with
// text, cluster colour by worst status through CSS classes only (no `style` in the generated HTML); TC-052 a marker
// opens the popup with number, name, category, status and the details link; TC-065 names are shown as text.
// E2E of the same slice runs in CI.
import { act, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import en from '../../shared/lib/i18n/en.json';
import { json, problem, renderRoute, type FakeApi } from './render';

const categories = [
  { id: 1, nameAr: 'أعمدة الإنارة', nameEn: 'Street lights', assetCount: 3 },
  { id: 2, nameAr: 'كاميرات', nameEn: 'Cameras', assetCount: 1 },
];
const asset = (id: number, name = `Lamp ${id}`) => ({
  id, assetNumber: `AST-${String(id).padStart(6, '0')}`, name, categoryId: 1, status: 'GOOD',
  registeredAt: '2026-02-28T21:30:00Z', hasPhoto: false,
});
const full = (id: number, name: string, status = 'GOOD') => ({
  ...asset(id, name), status, category: categories[0], lat: 24.7, lng: 46.7, notes: null, updatedAt: '2026-02-28T21:30:00Z', version: 1,
});
const POINTS = [[1, 24.71, 46.68, 'GOOD', 1], [2, 24.7101, 46.6801, 'OUT_OF_SERVICE', 1], [3, 26.0, 44.0, 'NEEDS_MAINTENANCE', 2]];

function fakeMap(options: { points?: unknown[][]; items?: ReturnType<typeof asset>[]; total?: number; names?: Record<number, string> } = {}): FakeApi {
  const { points = POINTS, items = [asset(1), asset(2)], total = items.length, names = {} } = options;
  return (path) => {
    if (path === '/api/categories') return json(200, categories);
    if (path === '/api/config') return json(200, { tileUrl: 'https://tiles.test/{z}/{x}/{y}.png' });
    if (path.startsWith('/api/assets/points')) return json(200, points);
    const one = /^\/api\/assets\/(\d+)$/.exec(path);
    if (one) return json(200, full(Number(one[1]), names[Number(one[1])] ?? `Lamp ${one[1]}`, one[1] === '2' ? 'OUT_OF_SERVICE' : 'GOOD'));
    if (path.startsWith('/api/assets')) return json(200, { items, total, page: 1 });
    return undefined;
  };
}

// jsdom has no layout: give the map a size so Leaflet and the cluster group draw the visible markers.
beforeEach(() => {
  vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(900);
  vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(600);
});
afterEach(() => vi.restoreAllMocks());

const pointCalls = (calls: { path: string }[]) => calls.map((c) => c.path).filter((p) => p.startsWith('/api/assets/points'));

describe('TC-050 map screen', () => {
  it('TC050_map_asks_points_with_the_list_filters_without_a_page_and_sets_data_ready', async () => {
    const r = renderRoute('/map?categoryIds=1&statuses=GOOD&from=2026-03-01&page=3', 'en', { api: fakeMap() });
    const region = await screen.findByRole('region', { name: en.map });
    await waitFor(() => expect(region).toHaveAttribute('data-ready', 'true'));
    expect(pointCalls(r.calls)).toEqual(['/api/assets/points?categoryIds=1&statuses=GOOD&from=2026-03-01']);
    expect(screen.getByRole('button', { name: `${en.remove}: ${en.cat}: Street lights` })).toBeInTheDocument();
    expect(screen.getByText('3 results')).toBeInTheDocument();
  });

  it('TC050_data_ready_is_not_set_before_the_first_points_arrive', async () => {
    let release: (value: Response) => void = () => undefined;
    const slow: FakeApi = (path) => (path.startsWith('/api/assets/points') ? new Promise<Response>((resolve) => { release = resolve; }) : fakeMap()(path, {}));
    renderRoute('/map', 'en', { api: slow });
    const region = await screen.findByRole('region', { name: en.map });
    expect(region).not.toHaveAttribute('data-ready');
    await waitFor(() => expect(release).not.toBe(undefined));
    await act(async () => { release(json(200, POINTS)); });
    await waitFor(() => expect(region).toHaveAttribute('data-ready', 'true'));
  });

  it('TC050_toggle_moves_between_map_and_list_with_the_same_filters_and_back_returns', async () => {
    const r = renderRoute('/map?categoryIds=2&statuses=GOOD&page=4', 'en', { api: fakeMap() });
    const user = userEvent.setup();
    const group = await screen.findByRole('group', { name: en.viewMode });
    expect(within(group).getByRole('button', { name: en.map })).toHaveAttribute('aria-pressed', 'true');
    await user.click(within(group).getByRole('button', { name: en.list }));
    await waitFor(() => expect(r.where()).toBe('/assets?categoryIds=2&statuses=GOOD'));
    const listGroup = await screen.findByRole('group', { name: en.viewMode });
    expect(within(listGroup).getByRole('button', { name: en.list })).toHaveAttribute('aria-pressed', 'true');
    await user.click(within(listGroup).getByRole('button', { name: en.map }));
    await waitFor(() => expect(r.where()).toBe('/map?categoryIds=2&statuses=GOOD'));
    await act(async () => { await r.router.navigate(-1); });
    await waitFor(() => expect(r.where()).toBe('/assets?categoryIds=2&statuses=GOOD'));
  });

  it('TC050_changing_a_filter_on_the_map_updates_the_url_and_asks_the_points_again', async () => {
    const r = renderRoute('/map?statuses=GOOD', 'en', { api: fakeMap() });
    const user = userEvent.setup();
    await screen.findByText('3 results');
    await user.click(screen.getByRole('button', { name: `${en.remove}: ${en.GOOD}` }));
    await waitFor(() => expect(r.where()).toBe('/map'));
    await waitFor(() => expect(pointCalls(r.calls)).toContain('/api/assets/points'));
  });

  it('TC050_no_results_show_the_empty_state_with_clear_and_the_map_stays', async () => {
    const r = renderRoute('/map?q=zzz', 'en', { api: fakeMap({ points: [], items: [], total: 0 }) });
    const user = userEvent.setup();
    expect(await screen.findAllByText(en.noResults)).not.toHaveLength(0);
    expect(screen.getByRole('region', { name: en.map })).toBeInTheDocument();
    await user.click(screen.getAllByRole('button', { name: en.clear })[0]!);
    await waitFor(() => expect(r.where()).toBe('/map'));
  });

  it('TC050_points_error_shows_an_alert_with_retry_that_asks_again', async () => {
    let fail = true;
    const flaky: FakeApi = (path, init) => (path.startsWith('/api/assets/points') && fail ? problem(500, 'INTERNAL') : fakeMap()(path, init));
    const r = renderRoute('/map', 'en', { api: flaky });
    const user = userEvent.setup();
    const alert = await screen.findByRole('alert', {}, { timeout: 4000 });
    fail = false;
    await user.click(within(alert).getByRole('button', { name: en.errors.retry }));
    await waitFor(() => expect(screen.queryByRole('alert')).not.toBeInTheDocument());
    expect(pointCalls(r.calls).length).toBeGreaterThanOrEqual(2);
  });

  it('TC050_results_column_lists_the_first_hundred_over_five_pages_and_says_how_many_there_are', async () => {
    const pages: string[] = [];
    const api: FakeApi = (path, init) => {
      const m = /^\/api\/assets\?(?:.*&)?page=(\d+)/.exec(path);
      if (path.startsWith('/api/assets?') || path === '/api/assets') {
        pages.push(m?.[1] ?? '1');
        const page = Number(m?.[1] ?? 1);
        return json(200, { items: Array.from({ length: 20 }, (_, i) => asset((page - 1) * 20 + i + 1)), total: 250, page });
      }
      return fakeMap()(path, init);
    };
    renderRoute('/map', 'en', { api });
    expect(await screen.findByText('Showing first 100 of 250. Narrow down with filters.')).toBeInTheDocument();
    expect(pages.sort()).toEqual(['1', '2', '3', '4', '5']);
    expect(within(screen.getByRole('list', { name: en.assets })).getAllByRole('listitem')).toHaveLength(100);
  });
});

describe('TC-051 markers and legend', () => {
  it('TC051_legend_names_the_three_statuses_in_text', async () => {
    const r = renderRoute('/map', 'en', { api: fakeMap() });
    await screen.findByText('3 results');
    const legend = r.container.querySelector('.legend')!;
    expect(within(legend as HTMLElement).getByText(en.GOOD)).toBeInTheDocument();
    expect(within(legend as HTMLElement).getByText(en.MAINT)).toBeInTheDocument();
    expect(within(legend as HTMLElement).getByText(en.OUT)).toBeInTheDocument();
  });

  it('TC051_each_status_has_its_own_marker_shape_class_and_a_name_with_status_and_category', async () => {
    const r = renderRoute('/map', 'en', { api: fakeMap({ points: [[1, 24.71, 46.68, 'GOOD', 1], [3, 26.0, 44.0, 'NEEDS_MAINTENANCE', 2], [4, 21.5, 39.2, 'OUT_OF_SERVICE', 2]] }) });
    await waitFor(() => expect(r.container.querySelector('.assets-map')).toHaveAttribute('data-ready', 'true'));
    // The view is fitted to all three, far apart: whatever is drawn as single markers carries a shape class and a name.
    const singles = Array.from(r.container.querySelectorAll<HTMLElement>('.mk'));
    for (const el of singles) {
      expect(el.className).toMatch(/\bmk (GOOD|MAINT|OUT)\b/);
      expect(el.getAttribute('title')).toMatch(/^(Good|Needs maintenance|Out of service), (Street lights|Cameras)$/);
    }
  });

  it('TC051_cluster_takes_the_worst_status_class_and_its_html_has_no_style_attribute', async () => {
    const r = renderRoute('/map', 'en', { api: fakeMap() });
    await waitFor(() => expect(r.container.querySelector('.assets-map')).toHaveAttribute('data-ready', 'true'));
    const clusters = Array.from(r.container.querySelectorAll<HTMLElement>('.cl'));
    expect(clusters.length).toBeGreaterThan(0);
    for (const cluster of clusters) {
      expect(cluster.className).toMatch(/\bcl (GOOD|MAINT|OUT) s[123]\b/);
      expect(cluster.innerHTML).not.toMatch(/style=/);
      expect(cluster.querySelector('.sr-only')?.textContent).toMatch(/^Assets: \d+$/);
    }
    const pair = clusters.find((c) => c.querySelector('[aria-hidden]')?.textContent === '2');
    if (pair) expect(pair.className).toContain('OUT'); // GOOD + OUT_OF_SERVICE → worst is OUT
  });
});

describe('TC-052 popup and TC-065 text', () => {
  it('TC052_choosing_a_row_opens_the_popup_with_number_name_category_status_and_details_link', async () => {
    const r = renderRoute('/map', 'en', { api: fakeMap({ points: [[1, 24.71, 46.68, 'GOOD', 1]], items: [asset(1)] }) });
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: /Lamp 1/ }));
    const popup = await waitFor(() => {
      const el = r.container.querySelector<HTMLElement>('.leaflet-popup-content');
      expect(el?.textContent).toContain('AST-000001');
      return el!;
    });
    expect(within(popup).getByText('Lamp 1')).toBeInTheDocument();
    expect(within(popup).getByText('Street lights')).toBeInTheDocument();
    expect(within(popup).getByText(en.GOOD)).toBeInTheDocument();
    expect(within(popup).getByText(en.noPhoto)).toBeInTheDocument();
    expect(within(popup).getByRole('link', { name: en.details })).toHaveAttribute('href', '/assets/1');
    expect(r.calls.map((c) => c.path)).toContain('/api/assets/1');
  });

  it('TC052_popup_error_offers_retry', async () => {
    let fail = true;
    const api: FakeApi = (path, init) => (path === '/api/assets/1' && fail ? problem(500, 'INTERNAL') : fakeMap({ points: [[1, 24.71, 46.68, 'GOOD', 1]], items: [asset(1)] })(path, init));
    const r = renderRoute('/map', 'en', { api });
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: /Lamp 1/ }));
    const popup = await waitFor(() => {
      const el = r.container.querySelector<HTMLElement>('.leaflet-popup-content [role=alert]');
      expect(el).not.toBeNull();
      return el!;
    }, { timeout: 4000 }); // a 5xx is retried once after a second before the error shows
    fail = false;
    await user.click(within(popup).getByRole('button', { name: en.errors.retry }));
    expect(await screen.findByRole('link', { name: en.details })).toBeInTheDocument();
  });

  it('TC065_markup_in_a_name_is_shown_as_text_in_the_column_and_the_popup', async () => {
    const evil = '<img src=x onerror=alert(1)>';
    const r = renderRoute('/map', 'en', { api: fakeMap({ points: [[1, 24.71, 46.68, 'GOOD', 1]], items: [asset(1, evil)], names: { 1: evil } }) });
    const user = userEvent.setup();
    const row = await screen.findByRole('button', { name: new RegExp(evil.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')) });
    await user.click(row);
    await waitFor(() => expect(r.container.querySelector('.leaflet-popup-content')?.textContent).toContain(evil));
    expect(r.container.querySelector('.leaflet-popup-content img[src="x"]')).toBeNull();
    expect(r.container.querySelector('.results img')).toBeNull();
  });
});
