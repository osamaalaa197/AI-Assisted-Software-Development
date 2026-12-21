// SCR-04 Assets list, converted from the G2 prototype (v1.4.4) `scrAssets` list view (FR-27–FR-30, FR-33; task-specs
// T-12): search, category, status chips, registration date range, mobile filter sheet, removable filter chips,
// 20 per page newest first, table on desktop and cards on phones. The filters live in the URL query (DD-06), so the
// page can be shared and the back button works. Names are rendered as text in <bdi> (TC-065).
import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router';
import { categoryName, formatDate, formatNumber } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import '../../../shared/ui/button.css';
import { EmptyState } from '../../../shared/ui/EmptyState';
import { ErrorState } from '../../../shared/ui/ErrorState';
import { Page } from '../../../shared/ui/Page';
import '../../../shared/ui/table.css';
import { Toast, toastOf } from '../../../shared/ui/Toast';
import { ASSETS_KEY, CATEGORY_LIST_KEY, fetchAssets, fetchCategoryList, type AssetListItem, type CategoryRef } from '../api/assets';
import { FilterBar } from '../components/FilterBar';
import { ListIcon } from '../components/ListIcons';
import { ViewToggle } from '../components/ViewToggle';
import { resultToastOf } from '../details/toastState';
import { NO_FILTERS, PAGE_SIZE, readFilters, STATUS_LABEL, toQuery, type Filters } from '../lib/filters';
import './asset-list.css';

export function AssetListPage() {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const navigate = useNavigate();
  const location = useLocation();
  const [params, setParams] = useSearchParams();
  // An archive hands its result over in router state (T-11): "Asset {n} deleted" (SCR-07 success toast). It is shown
  // once per navigation: closing it records the location it belongs to.
  const handed = useMemo(() => {
    const result = resultToastOf(location.state);
    return result?.key === 'deleted' ? toastOf(t('deleted', { n: result.n })) : null;
  }, [location.state, t]);
  const [closedFor, setClosedFor] = useState<string | null>(null);
  const toast = closedFor === location.key ? null : handed;
  const filters = readFilters(params);
  const apply = (next: Filters, replace = false) => setParams(toQuery(next), { replace });

  const categories = useQuery({ queryKey: CATEGORY_LIST_KEY, queryFn: fetchCategoryList });
  const list = useQuery({
    queryKey: [...ASSETS_KEY, toQuery(filters).toString()],
    queryFn: () => fetchAssets(filters),
    placeholderData: keepPreviousData,
  });

  const total = list.data?.total ?? 0;
  const pages = Math.max(1, Math.ceil(total / PAGE_SIZE));
  // A shared URL can name a page past the end: show the last page instead of an empty one.
  useEffect(() => {
    if (list.data && !list.isPlaceholderData && filters.page > pages) apply({ ...filters, page: pages }, true);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [list.data, list.isPlaceholderData, pages]);

  const prev = useRef<HTMLButtonElement>(null);
  const next = useRef<HTMLButtonElement>(null);
  const edgeFocus = useRef<'prev' | 'next' | null>(null);
  const goTo = (page: number) => {
    // Focus must stay on a live control when the pressed button becomes disabled at an edge (RV-AR-02): moved once the
    // new page has rendered.
    edgeFocus.current = page <= 1 ? 'next' : page >= pages ? 'prev' : null;
    apply({ ...filters, page });
  };
  useEffect(() => {
    const edge = edgeFocus.current;
    edgeFocus.current = null;
    (edge === 'prev' ? prev : edge === 'next' ? next : null)?.current?.focus();
  }, [filters.page]);

  const categoryById = new Map<number, CategoryRef>((categories.data ?? []).map((c) => [c.id, c]));
  const nameOf = (id: number) => {
    const category = categoryById.get(id);
    return category ? categoryName(category, lang) : '';
  };
  const badge = (status: string) => {
    const key = STATUS_LABEL[status as keyof typeof STATUS_LABEL];
    return <span className={`badge ${key}`}><span className={`shape ${key}`} aria-hidden="true" />{t(key)}</span>;
  };
  const clear = () => apply(NO_FILTERS);
  const open = (id: number) => void navigate(`/assets/${id}`);
  const items: AssetListItem[] = list.data?.items ?? [];

  return (
    <Page title={t('assets')} actions={<>{list.data ? <span className="count" aria-live="polite">{t('results', { count: total })}</span> : null}<ViewToggle view="list" filters={filters} /></>}>
      <Toast message={toast} onDone={() => setClosedFor(location.key)} />
      <FilterBar filters={filters} categories={categories.data ?? []} apply={apply} />

      {list.isError && !list.data ? <ErrorState error={list.error} onRetry={() => void list.refetch()} /> : null}
      {list.isPending ? (
        <div className="skeleton" aria-busy="true">
          {Array.from({ length: 6 }, (_, i) => <div key={i} className="skeleton-row" />)}
        </div>
      ) : null}
      {list.data && items.length === 0 ? (
        <EmptyState icon="search" title={t('noResults')} text={t('noResultsSub')}
          action={<button type="button" className="btn sm" onClick={clear}>{t('clear')}</button>} />
      ) : null}
      {items.length ? (
        <>
          <div className="cards show-m">
            {items.map((a) => (
              <Link key={a.id} to={`/assets/${a.id}`} className="rcard">
                <strong><bdi>{a.name}</bdi></strong>
                {badge(a.status)}
                <span className="meta">
                  <span className="num-t" dir="ltr">{a.assetNumber}</span> · <bdi>{nameOf(a.categoryId)}</bdi> · <span className="num-t">{formatDate(a.registeredAt, lang)}</span>
                </span>
              </Link>
            ))}
          </div>
          <table className="hide-m">
            <thead>
              <tr>
                <th scope="col">{t('num')}</th>
                <th scope="col">{t('name')}</th>
                <th scope="col">{t('cat')}</th>
                <th scope="col">{t('status')}</th>
                <th scope="col">{t('reg')}</th>
              </tr>
            </thead>
            <tbody>
              {items.map((a) => (
                <tr key={a.id} className="click" onClick={() => open(a.id)}>
                  <td className="num-t"><Link to={`/assets/${a.id}`} dir="ltr">{a.assetNumber}</Link></td>
                  <td><bdi>{a.name}</bdi></td>
                  <td><bdi>{nameOf(a.categoryId)}</bdi></td>
                  <td>{badge(a.status)}</td>
                  <td className="num-t">{formatDate(a.registeredAt, lang)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <nav className="pager" aria-label={t('page')}>
            <button type="button" className="btn sm" ref={prev} disabled={filters.page <= 1} aria-label={t('prev')} onClick={() => goTo(filters.page - 1)}>
              <ListIcon name="back" flip />
            </button>
            <span className="num-t">{t('page')} {formatNumber(filters.page, lang)} {t('of')} {formatNumber(pages, lang)}</span>
            <button type="button" className="btn sm" ref={next} disabled={filters.page >= pages} aria-label={t('next')} onClick={() => goTo(filters.page + 1)}>
              <ListIcon name="fwd" flip />
            </button>
          </nav>
        </>
      ) : null}
    </Page>
  );
}
