// The filter bar shared by the list (SCR-04) and the map (SCR-03): search box, category menu, status chips, date range,
// mobile filter sheet, "Clear" and the removable chips. Moved out of the list page unchanged in behaviour (task-specs
// T-13: "list ↔ map share the URL filters" — one set of controls, one URL, DD-06). The page owns the URL: it reads
// the filters and passes `apply`, which writes them back (page reset to 1 by `change`).
import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { formatNumber } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import '../../../shared/ui/button.css';
import { Icon } from '../../../shared/ui/Icon';
import type { CategoryRef } from '../api/assets';
import { isoToTyped } from '../lib/dates';
import { filterCount, hasFilters, NO_FILTERS, STATUS_LABEL, type Filters } from '../lib/filters';
import { categoryName } from '../../../shared/lib/format';
import { CategoryFilter } from './CategoryFilter';
import { DateRangeFields } from './DateRangeFields';
import { FilterSheet } from './FilterSheet';
import { ListIcon } from './ListIcons';
import { StatusChips } from './StatusChips';
import '../pages/asset-list.css';

const SEARCH_DELAY_MS = 300;

export function FilterBar({ filters, categories, apply }: {
  filters: Filters;
  categories: CategoryRef[];
  apply: (next: Filters, replace?: boolean) => void;
}) {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const change = (patch: Partial<Filters>) => apply({ ...filters, ...patch, page: 1 });

  // Search box: typing waits 300 ms (prototype) and replaces the history entry, so Back does not step through letters.
  const [qText, setQText] = useState(filters.q);
  const committedQ = useRef(filters.q);
  // The wait can end after another filter changed the URL: the timer reads the newest filters, never its own render's.
  const latest = useRef(filters);
  const applyRef = useRef(apply);
  useEffect(() => {
    latest.current = filters;
    applyRef.current = apply;
  });
  useEffect(() => {
    if (filters.q !== committedQ.current) {
      committedQ.current = filters.q;
      setQText(filters.q);
    }
  }, [filters.q]);
  useEffect(() => {
    if (qText === committedQ.current) return;
    const timer = setTimeout(() => {
      committedQ.current = qText;
      applyRef.current({ ...latest.current, q: qText, page: 1 }, true);
    }, SEARCH_DELAY_MS);
    return () => clearTimeout(timer);
  }, [qText]);

  const [rangeOpen, setRangeOpen] = useState(filters.from !== '' || filters.to !== '');
  const [sheetOpener, setSheetOpener] = useState<HTMLElement | null>(null);

  const categoryById = new Map<number, CategoryRef>(categories.map((c) => [c.id, c]));
  const nameOf = (id: number) => {
    const category = categoryById.get(id);
    return category ? categoryName(category, lang) : '';
  };
  const chips: { key: string; label: string; remove: () => void }[] = [
    ...filters.cats.map((id) => ({ key: `c${id}`, label: `${t('cat')}: ${nameOf(id)}`, remove: () => change({ cats: filters.cats.filter((c) => c !== id) }) })),
    ...filters.sts.map((s) => ({ key: s, label: t(STATUS_LABEL[s]), remove: () => change({ sts: filters.sts.filter((x) => x !== s) }) })),
    ...(filters.from ? [{ key: 'from', label: `${t('from')} ${isoToTyped(filters.from, lang)}`, remove: () => change({ from: '' }) }] : []),
    ...(filters.to ? [{ key: 'to', label: `${t('to')} ${isoToTyped(filters.to, lang)}`, remove: () => change({ to: '' }) }] : []),
  ];
  const count = filterCount(filters);
  const clear = () => apply(NO_FILTERS);

  return (
    <>
      <div className="toolbar">
        <div className="search">
          <Icon name="search" />
          <input type="search" value={qText} placeholder={t('search')} aria-label={t('search')} maxLength={100} onChange={(e) => setQText(e.target.value)} />
        </div>
        <span className="desk">
          <CategoryFilter categories={categories} value={filters.cats} onChange={(cats) => change({ cats })} />
          <StatusChips value={filters.sts} onChange={(sts) => change({ sts })} />
          <button type="button" className="btn sm" aria-expanded={rangeOpen} onClick={() => setRangeOpen(!rangeOpen)}>
            <ListIcon name="cal" />
            {t('regRange')}
            {filters.from || filters.to ? <span className="badge-n" aria-hidden="true">•</span> : null}
          </button>
        </span>
        <button type="button" className="btn filter-btn" onClick={(e) => setSheetOpener(e.currentTarget)}>
          <ListIcon name="filter" />
          {t('filters')}
          {count ? <span className="badge-n">{formatNumber(count, lang)}</span> : null}
        </button>
        {hasFilters(filters) ? <button type="button" className="btn link" onClick={clear}>{t('clear')}</button> : null}
        {rangeOpen ? (
          <div className="more desk open"><DateRangeFields from={filters.from} to={filters.to} onChange={(range) => change(range)} /></div>
        ) : null}
      </div>
      {chips.length ? (
        <div className="active-f">
          {chips.map((chip) => (
            <button key={chip.key} type="button" className="fchip" aria-label={`${t('remove')}: ${chip.label}`} onClick={chip.remove}>
              {chip.label}
              <Icon name="x" />
            </button>
          ))}
        </div>
      ) : null}
      {sheetOpener ? (
        <FilterSheet filters={filters} categories={categories} opener={sheetOpener}
          onApply={(draft) => { setSheetOpener(null); apply({ ...draft, q: filters.q, page: 1 }); }} />
      ) : null}
    </>
  );
}
