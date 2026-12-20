// SCR-04 Assets list (T-12 part 2): TC-057 dates typed in every accepted form (also Arabic-Indic digits), a date that
// does not exist or a reversed range is refused under its field and nothing is requested, filters live in the URL and
// are sent to the API with ISO dates and repeated keys; TC-059 20 per page with «Page n of m» and the next page asked
// for; the empty state clears the filters. The fake API stands in for /api/assets and /api/categories.
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { typedDateToIso } from '../../features/assets/lib/dates';
import { readFilters, toQuery } from '../../features/assets/lib/filters';
import en from '../../shared/lib/i18n/en.json';
import { json, renderRoute, type FakeApi } from './render';

const categories = [
  { id: 1, nameAr: 'أعمدة الإنارة', nameEn: 'Street lights', assetCount: 3 },
  { id: 2, nameAr: 'كاميرات', nameEn: 'Cameras', assetCount: 1 },
];
const item = (id: number) => ({
  id, assetNumber: `AST-${String(id).padStart(6, '0')}`, name: `Lamp ${id}`, categoryId: 1, status: 'GOOD',
  registeredAt: '2026-02-28T21:30:00Z', hasPhoto: false,
});

function fakeList(total: number, items = [item(1), item(2)]): FakeApi {
  return (path) => {
    if (path === '/api/categories') return json(200, categories);
    if (path.startsWith('/api/assets')) return json(200, { items, total, page: 1 });
    return undefined;
  };
}
const listCalls = (calls: { path: string }[]) => calls.map((c) => c.path).filter((p) => p.startsWith('/api/assets'));

describe('TC-057 typed dates and filters', () => {
  it.each([
    ['01/03/2026', '2026-03-01'],
    ['1.3.2026', '2026-03-01'],
    ['01-03-2026', '2026-03-01'],
    ['01032026', '2026-03-01'],
    ['٠١/٠٣/٢٠٢٦', '2026-03-01'],
    ['۰۱۰۳۲۰۲۶', '2026-03-01'],
    ['', ''],
  ])('TC057_%s_is_accepted_as_%s', (typed, iso) => {
    expect(typedDateToIso(typed)).toBe(iso);
  });

  it.each(['31/02/2026', '2026-03-01', '1/13/2026', 'abc', '29/02/2025'])('TC057_%s_is_refused', (typed) => {
    expect(typedDateToIso(typed)).toBeNull();
  });

  it('TC057_url_state_round_trips_with_repeated_keys_and_drops_invalid_values', () => {
    const filters = readFilters(new URLSearchParams(
      'q=lamp&categoryIds=1&categoryIds=2&categoryIds=x&statuses=GOOD&statuses=BAD&from=2026-03-01&to=01/03/2026&page=0'));
    expect(filters).toEqual({ q: 'lamp', cats: [1, 2], sts: ['GOOD'], from: '2026-03-01', to: '', page: 1 });
    expect(toQuery(filters).toString()).toBe('q=lamp&categoryIds=1&categoryIds=2&statuses=GOOD&from=2026-03-01');
  });

  it('TC057_filters_in_the_url_are_sent_to_the_api_and_shown_as_removable_chips', async () => {
    const r = renderRoute('/assets?categoryIds=2&statuses=GOOD&from=2026-03-01&to=2026-03-01', 'en', { api: fakeList(2) });
    expect(await screen.findAllByText('Lamp 1')).not.toHaveLength(0);
    expect(listCalls(r.calls)).toContain('/api/assets?categoryIds=2&statuses=GOOD&from=2026-03-01&to=2026-03-01');
    const user = userEvent.setup();
    await user.click(screen.getByRole('button', { name: `${en.remove}: ${en.from} 01/03/2026` }));
    await waitFor(() => expect(r.where()).toBe('/assets?categoryIds=2&statuses=GOOD&to=2026-03-01'));
  });

  it('TC057_a_date_that_does_not_exist_is_refused_under_its_field_and_nothing_is_requested', async () => {
    const r = renderRoute('/assets', 'en', { api: fakeList(2) });
    const user = userEvent.setup();
    await screen.findAllByText('Lamp 1');
    await user.click(screen.getAllByRole('button', { name: en.regRange })[0]!);
    const field = screen.getAllByLabelText(en.from)[0]!;
    await user.type(field, '31/02/2026');
    await user.tab();
    expect(field).toHaveAttribute('aria-invalid', 'true');
    expect(field).toHaveAccessibleDescription('Enter the date as DD/MM/YYYY');
    expect(r.where()).toBe('/assets');
  });

  it('TC057_start_after_end_shows_the_date_range_text_on_the_field_and_applies_nothing', async () => {
    const r = renderRoute('/assets?to=2026-03-01', 'en', { api: fakeList(2) });
    const user = userEvent.setup();
    await screen.findAllByText('Lamp 1');
    const from = screen.getAllByLabelText(en.from)[0]!;
    await user.type(from, '02/03/2026');
    await user.tab();
    expect(from).toHaveAccessibleDescription(en.errors.INVALID_VALUE.dateRange);
    expect(r.where()).toBe('/assets?to=2026-03-01');
  });

  it('TC057_a_typed_valid_range_is_sent_as_iso_dates', async () => {
    const r = renderRoute('/assets', 'ar', { api: fakeList(2) });
    const user = userEvent.setup();
    await screen.findAllByText('Lamp 1');
    await user.click(screen.getAllByRole('button', { name: 'تاريخ التسجيل' })[0]!);
    await user.type(screen.getAllByLabelText('من')[0]!, '١/٣/٢٠٢٦');
    await user.tab();
    await user.type(screen.getAllByLabelText('إلى')[0]!, '01032026{Enter}');
    await waitFor(() => expect(r.where()).toBe('/assets?from=2026-03-01&to=2026-03-01'));
  });

  it('TC057_text_search_waits_then_replaces_the_page_and_goes_to_the_api', async () => {
    const r = renderRoute('/assets?page=2', 'en', { api: fakeList(45) });
    const user = userEvent.setup();
    await screen.findAllByText('Lamp 1');
    await user.type(screen.getByRole('searchbox', { name: en.search }), 'Lamp');
    await waitFor(() => expect(r.where()).toBe('/assets?q=Lamp'));
    await waitFor(() => expect(listCalls(r.calls)).toContain('/api/assets?q=Lamp'));
  });

  it('TC057_a_filter_changed_while_the_search_text_is_pending_keeps_both', async () => {
    const r = renderRoute('/assets', 'en', { api: fakeList(2) });
    const user = userEvent.setup();
    await screen.findAllByText('Lamp 1');
    await user.type(screen.getByRole('searchbox', { name: en.search }), 'Lamp');
    await user.click(screen.getAllByRole('button', { name: en.GOOD })[0]!); // before the 300 ms wait ends
    await waitFor(() => expect(r.where()).toBe('/assets?q=Lamp&statuses=GOOD'));
  });

  it('TC057_category_is_a_multi_select_and_sends_every_chosen_id', async () => {
    const r = renderRoute('/assets', 'en', { api: fakeList(2) });
    const user = userEvent.setup();
    await screen.findAllByText('Lamp 1');
    await user.click(screen.getByText(en.allCats));
    await user.click(screen.getByRole('checkbox', { name: 'Street lights' }));
    await user.click(screen.getByRole('checkbox', { name: 'Cameras' }));
    await waitFor(() => expect(r.where()).toBe('/assets?categoryIds=1&categoryIds=2'));
    await waitFor(() => expect(listCalls(r.calls)).toContain('/api/assets?categoryIds=1&categoryIds=2'));
  });

  it('TC057_empty_result_offers_clear_filters', async () => {
    const r = renderRoute('/assets?statuses=OUT_OF_SERVICE', 'en', { api: fakeList(0, []) });
    const user = userEvent.setup();
    expect(await screen.findByText(en.noResults)).toBeInTheDocument();
    await user.click(screen.getAllByRole('button', { name: en.clear }).at(-1)!);
    await waitFor(() => expect(r.where()).toBe('/assets'));
  });
});

describe('TC-059 paging', () => {
  it('TC059_shows_page_n_of_m_for_20_per_page_and_asks_for_the_next_page', async () => {
    const r = renderRoute('/assets', 'en', { api: fakeList(45) });
    const user = userEvent.setup();
    await screen.findAllByText('Lamp 1');
    const pager = screen.getByRole('navigation', { name: en.page });
    expect(within(pager).getByText(`${en.page} 1 ${en.of} 3`)).toBeInTheDocument();
    expect(within(pager).getByRole('button', { name: en.prev })).toBeDisabled();
    await user.click(within(pager).getByRole('button', { name: en.next }));
    await waitFor(() => expect(r.where()).toBe('/assets?page=2'));
    expect(listCalls(r.calls)).toContain('/api/assets?page=2');
  });

  it('TC059_a_page_past_the_end_goes_to_the_last_page', async () => {
    const r = renderRoute('/assets?page=9', 'en', { api: fakeList(45) });
    await screen.findAllByText('Lamp 1');
    await waitFor(() => expect(r.where()).toBe('/assets?page=3'));
  });
});
