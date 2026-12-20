// List filters as URL state (task-specs T-12: "filters in the URL query"). The browser's query string uses the API's
// own names — `q`, repeated `categoryIds`, repeated `statuses`, ISO `from` / `to`, `page` — so a list URL can be
// shared and the map (T-13) reuses it. Values that would not pass the API's validation table are dropped on read.
export const STATUSES = ['GOOD', 'NEEDS_MAINTENANCE', 'OUT_OF_SERVICE'] as const;
export type Status = (typeof STATUSES)[number];
/** Prototype string keys of the three statuses (i18n). */
export const STATUS_LABEL: Record<Status, 'GOOD' | 'MAINT' | 'OUT'> = { GOOD: 'GOOD', NEEDS_MAINTENANCE: 'MAINT', OUT_OF_SERVICE: 'OUT' };

export const PAGE_SIZE = 20;
export const QUERY_MAX = 100;

export type Filters = { q: string; cats: number[]; sts: Status[]; from: string; to: string; page: number };
export const NO_FILTERS: Filters = { q: '', cats: [], sts: [], from: '', to: '', page: 1 };

const ISO = /^\d{4}-\d{2}-\d{2}$/;
const isoOrEmpty = (value: string | null) => (value && ISO.test(value) ? value : '');

export function readFilters(params: URLSearchParams): Filters {
  const page = Number(params.get('page'));
  const cats = params.getAll('categoryIds').map(Number).filter((id) => Number.isInteger(id) && id > 0);
  const sts = params.getAll('statuses').filter((s): s is Status => (STATUSES as readonly string[]).includes(s));
  return {
    q: (params.get('q') ?? '').slice(0, QUERY_MAX),
    cats: [...new Set(cats)],
    sts: [...new Set(sts)],
    from: isoOrEmpty(params.get('from')),
    to: isoOrEmpty(params.get('to')),
    page: Number.isInteger(page) && page >= 1 && page <= 10_000 ? page : 1,
  };
}

export function toQuery(filters: Filters): URLSearchParams {
  const params = new URLSearchParams();
  if (filters.q.trim()) params.set('q', filters.q);
  filters.cats.forEach((id) => params.append('categoryIds', String(id)));
  filters.sts.forEach((s) => params.append('statuses', s));
  if (filters.from) params.set('from', filters.from);
  if (filters.to) params.set('to', filters.to);
  if (filters.page > 1) params.set('page', String(filters.page));
  return params;
}

/** Number of active filters other than the text (the sheet button's badge, prototype `nFilt`). */
export const filterCount = (f: Filters) => f.cats.length + f.sts.length + (f.from ? 1 : 0) + (f.to ? 1 : 0);
export const hasFilters = (f: Filters) => filterCount(f) > 0 || f.q.trim() !== '';
