// SCR-02 Dashboard (T-14 part 2; FR-31; screen-specs SCR-02; ui-spec §5, §7): the counts the API returns are shown as
// given, digits follow the UI language, the empty and error states, and the manual refresh. TC-061 (web part): the
// numbers on the screen are the API's counts. The fake API stands in for GET /api/dashboard.
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { json, problem, renderRoute, VIEWER, type FakeApi } from './render';

const dashboard = {
  total: 1234,
  byStatus: { GOOD: 1000, NEEDS_MAINTENANCE: 200, OUT_OF_SERVICE: 34 },
  byCategory: [
    { id: 1, nameAr: 'إشارات مرور', nameEn: 'Traffic signs', count: 1000 },
    { id: 2, nameAr: 'مقاعد', nameEn: 'Benches', count: 234 },
  ],
};

const empty = {
  total: 0,
  byStatus: { GOOD: 0, NEEDS_MAINTENANCE: 0, OUT_OF_SERVICE: 0 },
  byCategory: [{ id: 1, nameAr: 'إشارات مرور', nameEn: 'Traffic signs', count: 0 }],
};

const answering = (body: unknown): FakeApi => (path) => (path === '/api/dashboard' ? json(200, body) : undefined);

describe('SCR-02 Dashboard', () => {
  it('TC061_counts_in_English_show_the_api_numbers_with_a_comma_separator_and_the_categories_in_the_order_given', async () => {
    renderRoute('/', 'en', { api: answering(dashboard) });

    expect(await screen.findByRole('heading', { level: 1, name: 'Dashboard' })).toBeInTheDocument();
    expect(await screen.findByText('1,234')).toBeInTheDocument();

    const statuses = await screen.findByRole('list', { name: 'By status' });
    expect(within(statuses).getByText('Good').closest('li')).toHaveTextContent('1,000');
    expect(within(statuses).getByText('Needs maintenance').closest('li')).toHaveTextContent('200');
    expect(within(statuses).getByText('Out of service').closest('li')).toHaveTextContent('34');

    const categories = within(await screen.findByRole('list', { name: 'Assets by category' })).getAllByRole('listitem');
    expect(categories.map((li) => li.textContent)).toEqual([
      expect.stringContaining('Traffic signs'),
      expect.stringContaining('Benches'),
    ]);
    expect(categories[1]).toHaveTextContent('234');
  });

  it('TC061_counts_in_Arabic_use_Arabic_digits_and_the_Arabic_separator', async () => {
    renderRoute('/', 'ar', { api: answering(dashboard) });

    expect(await screen.findByText('١٬٢٣٤')).toBeInTheDocument();
    const statuses = await screen.findByRole('list', { name: 'حسب الحالة' });
    expect(within(statuses).getByText('١٬٠٠٠')).toBeInTheDocument();
  });

  it('TC061_zero_assets_show_zeros_no_assets_yet_and_the_add_action_for_an_admin_only', async () => {
    const { unmount } = renderRoute('/', 'en', { api: answering(empty) });
    expect(await screen.findByText('No assets yet')).toBeInTheDocument();
    // "Add asset" also sits in the admin shell navigation: the page action is the one inside <main>.
    expect(within(screen.getByRole('main')).getByRole('link', { name: 'Add asset' })).toHaveAttribute('href', '/assets/new');
    unmount();

    renderRoute('/', 'en', { me: VIEWER, api: answering(empty) });
    expect(await screen.findByText('No assets yet')).toBeInTheDocument();
    expect(within(screen.getByRole('main')).queryByRole('link', { name: 'Add asset' })).toBeNull();
  });

  it('TC061_a_failed_load_says_the_indicators_could_not_load_and_Retry_loads_them', async () => {
    let calls = 0;
    renderRoute('/', 'en', {
      api: (path) => {
        if (path !== '/api/dashboard') return undefined;
        calls += 1;
        // The query retries a 5xx once (renderRoute's QueryClient), so the first two answers fail.
        return calls <= 2 ? problem(500, 'INTERNAL_ERROR') : json(200, dashboard);
      },
    });

    expect(await screen.findByRole('alert', undefined, { timeout: 4000 })).toHaveTextContent("Couldn't load indicators");
    await userEvent.click(screen.getByRole('button', { name: 'Retry' }));
    expect(await screen.findByText('1,234')).toBeInTheDocument();
    expect(calls).toBe(3);
  });

  it('TC061_refresh_data_asks_the_server_again_and_shows_the_new_counts', async () => {
    let total = 1234;
    let calls = 0;
    renderRoute('/', 'en', {
      api: (path) => {
        if (path !== '/api/dashboard') return undefined;
        calls += 1;
        return json(200, { ...dashboard, total });
      },
    });
    expect(await screen.findByText('1,234')).toBeInTheDocument();

    total = 1235;
    await userEvent.click(screen.getByRole('button', { name: 'Refresh data' }));
    await waitFor(() => expect(screen.getByText('1,235')).toBeInTheDocument());
    expect(calls).toBe(2);
  });
});
