// Mobile filter sheet (prototype `openSheet`, ui-spec §13): focus moves in, Tab is trapped, Esc closes, focus returns
// to the Filters button. Changes are collected and applied when the sheet closes («Show results», ✕, Esc, backdrop).
import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import '../../../shared/ui/button.css';
import { Icon } from '../../../shared/ui/Icon';
import type { CategoryRef } from '../api/assets';
import type { Filters } from '../lib/filters';
import { CategoryFilter } from './CategoryFilter';
import { DateRangeFields } from './DateRangeFields';
import { StatusChips } from './StatusChips';

const FOCUSABLE = 'button, select, input, [tabindex]:not([tabindex="-1"])';

export function FilterSheet({ filters, categories, onApply, opener }: {
  filters: Filters;
  categories: CategoryRef[];
  onApply: (next: Filters) => void;
  opener: HTMLElement;
}) {
  const { t } = useTranslation();
  const [draft, setDraft] = useState(filters);
  const sheet = useRef<HTMLDivElement>(null);

  const close = () => {
    onApply(draft);
    opener.focus();
  };
  useEffect(() => {
    const first = sheet.current?.querySelector<HTMLElement>(FOCUSABLE);
    first?.focus();
  }, []);

  const onKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Escape') {
      e.preventDefault();
      close();
    } else if (e.key === 'Tab') {
      const items = [...(sheet.current?.querySelectorAll<HTMLElement>(FOCUSABLE) ?? [])].filter((el) => !(el as HTMLButtonElement).disabled);
      if (!items.length) return;
      const index = items.indexOf(document.activeElement as HTMLElement);
      if (e.shiftKey && index <= 0) {
        e.preventDefault();
        items[items.length - 1]!.focus();
      } else if (!e.shiftKey && index === items.length - 1) {
        e.preventDefault();
        items[0]!.focus();
      }
    }
  };

  return (
    <div className="sheet-bg open" onKeyDown={onKeyDown} onClick={(e) => e.target === e.currentTarget && close()}>
      <div className="sheet" role="dialog" aria-modal="true" aria-label={t('filters')} ref={sheet}>
        <div className="sheet-head">
          <h2>{t('filters')}</h2>
          <button type="button" className="icon-btn" aria-label={t('close')} onClick={close}><Icon name="x" /></button>
        </div>
        <div>
          <span className="lbl">{t('cat')}</span>
          <CategoryFilter inline categories={categories} value={draft.cats} onChange={(cats) => setDraft({ ...draft, cats, page: 1 })} />
        </div>
        <div>
          <span className="lbl">{t('status')}</span>
          <StatusChips value={draft.sts} onChange={(sts) => setDraft({ ...draft, sts, page: 1 })} />
        </div>
        <div>
          <span className="lbl">{t('regRange')}</span>
          <div className="date-range"><DateRangeFields from={draft.from} to={draft.to} onChange={(range) => setDraft({ ...draft, ...range, page: 1 })} /></div>
        </div>
        <button type="button" className="btn primary apply" onClick={close}>{t('apply')}</button>
      </div>
    </div>
  );
}
