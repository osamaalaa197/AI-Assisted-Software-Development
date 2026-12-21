// SCR-03 Assets map, converted from the G2 prototype (v1.4.4) `scrAssets` map view (FR-23–FR-25, FR-27–FR-29;
// task-specs T-13): the list's filter bar and URL filters (DD-06), a results column beside the map on desktop
// (first 100, prototype), the status legend, clustered markers and a popup. Phones show the map full width with
// notices on top (T-13 Q13). Names are rendered as text in <bdi> (TC-065).
import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useCallback, useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router';
import { errorKey } from '../../../shared/api/errors';
import { categoryName, formatNumber } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import '../../../shared/ui/button.css';
import { EmptyState } from '../../../shared/ui/EmptyState';
import { ErrorState } from '../../../shared/ui/ErrorState';
import { Icon } from '../../../shared/ui/Icon';
import { MapLegend } from '../../../shared/ui/MapLegend';
import { Page } from '../../../shared/ui/Page';
import {
  CATEGORY_LIST_KEY, COLUMN_KEY, COLUMN_LIMIT, fetchCategoryList, fetchColumn, fetchPoints, POINTS_KEY,
} from '../api/assets';
import { AssetMap, type Focus } from '../components/AssetMap';
import { FilterBar } from '../components/FilterBar';
import { ViewToggle } from '../components/ViewToggle';
import { NO_FILTERS, readFilters, STATUS_LABEL, toQuery, type Filters } from '../lib/filters';
import '../pages/asset-list.css';

/** The results column exists from 821 px up (CSS hides it below); its requests are not sent on phones. */
const DESKTOP = '(min-width: 821px)';
function useDesktop() {
  const [desktop, setDesktop] = useState(() => window.matchMedia?.(DESKTOP).matches ?? true);
  useEffect(() => {
    const query = window.matchMedia?.(DESKTOP);
    if (!query) return undefined;
    const onChange = () => setDesktop(query.matches);
    query.addEventListener('change', onChange);
    return () => query.removeEventListener('change', onChange);
  }, []);
  return desktop;
}

export function AssetMapPage() {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const [params, setParams] = useSearchParams();
  const filters = readFilters(params);
  // The map has no pages: whatever page a shared list URL carried is ignored (T-13 Q2).
  const mapFilters: Filters = { ...filters, page: 1 };
  const apply = (next: Filters, replace = false) => setParams(toQuery({ ...next, page: 1 }), { replace });
  const queryText = toQuery(mapFilters).toString();
  const desktop = useDesktop();

  const categories = useQuery({ queryKey: CATEGORY_LIST_KEY, queryFn: fetchCategoryList });
  const points = useQuery({
    queryKey: [...POINTS_KEY, queryText],
    queryFn: () => fetchPoints(mapFilters),
    placeholderData: keepPreviousData,
  });
  const column = useQuery({
    queryKey: [...COLUMN_KEY, queryText],
    queryFn: () => fetchColumn(mapFilters),
    placeholderData: keepPreviousData,
    enabled: desktop,
  });

  const nameOf = useCallback((id: number) => {
    const category = categories.data?.find((c) => c.id === id);
    return category ? categoryName(category, lang) : '';
  }, [categories.data, lang]);

  const [focus, setFocus] = useState<Focus | null>(null);
  const select = (id: number) => setFocus((current) => ({ id, n: (current?.n ?? 0) + 1 }));
  const clear = () => apply(NO_FILTERS);

  const total = points.data?.length ?? 0;
  const empty = points.data !== undefined && total === 0;
  const items = column.data?.items ?? [];
  const badge = (status: string) => {
    const key = STATUS_LABEL[status as keyof typeof STATUS_LABEL];
    return <span className={`badge ${key}`}><span className={`shape ${key}`} aria-hidden="true" />{t(key)}</span>;
  };

  return (
    <Page title={t('map')} actions={<>{points.data ? <span className="count" aria-live="polite">{t('results', { count: total })}</span> : null}<ViewToggle view="map" filters={mapFilters} /></>}>
      <FilterBar filters={mapFilters} categories={categories.data ?? []} apply={apply} />
      <div className="split v-map">
        <div className="results">
          {column.isError && !column.data ? <ErrorState error={column.error} onRetry={() => void column.refetch()} /> : null}
          {empty ? (
            <EmptyState icon="search" title={t('noResults')} text={t('noResultsSub')}
              action={<button type="button" className="btn sm" onClick={clear}>{t('clear')}</button>} />
          ) : null}
          {items.length ? (
            <ul className="res-list" aria-label={t('assets')}>
              {items.map((a) => (
                <li key={a.id}>
                  <button type="button" className="rcard" aria-current={focus?.id === a.id} onClick={() => select(a.id)}>
                    <strong><bdi>{a.name}</bdi></strong>
                    {badge(a.status)}
                    <span className="meta"><span className="num-t" dir="ltr">{a.assetNumber}</span> · <bdi>{nameOf(a.categoryId)}</bdi></span>
                  </button>
                </li>
              ))}
            </ul>
          ) : null}
          {column.data && column.data.total > COLUMN_LIMIT ? (
            <div className="more-n">{t('showing', { a: formatNumber(COLUMN_LIMIT, lang), b: formatNumber(column.data.total, lang) })}</div>
          ) : null}
        </div>
        <div className="mapcol">
          <AssetMap points={points.data} categoryName={nameOf} focus={focus} />
          <div className="legend-slot">
            <MapLegend items={(['GOOD', 'MAINT', 'OUT'] as const).map((shape) => ({ shape, label: t(shape) }))} />
          </div>
          {points.isError ? (
            <div className="map-note err" role="alert">
              <span><Icon name="alert" /> {t(errorKey(points.error))}</span>
              <button type="button" className="btn sm" onClick={() => void points.refetch()}><Icon name="refresh" />{t('errors.retry')}</button>
            </div>
          ) : empty ? (
            <div className="map-note show-m" role="status">
              <span>{t('noResults')}</span>
              <button type="button" className="btn sm" onClick={clear}>{t('clear')}</button>
            </div>
          ) : null}
        </div>
      </div>
    </Page>
  );
}
