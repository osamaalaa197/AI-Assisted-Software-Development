// Category multi-select (ui-spec §SCR-04 filter bar "Category multi-select"; api-contract `categoryIds[]`): a native
// <details> menu on the toolbar (closes on Esc, outside click and focus leaving) and the same checkboxes inline in the
// mobile sheet. The summary says «All categories», the one name, or «Category (n)».
import { useEffect, useId, useRef } from 'react';
import { useTranslation } from 'react-i18next';
import { categoryName, formatNumber } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import type { CategoryRef } from '../api/assets';

function Options({ categories, value, onChange }: { categories: CategoryRef[]; value: number[]; onChange: (ids: number[]) => void }) {
  const { t, i18n } = useTranslation();
  return (
    <div className="cat-options" role="group" aria-label={t('cat')}>
      {categories.map((category) => (
        <label key={category.id} className="cat-option">
          <input
            type="checkbox"
            checked={value.includes(category.id)}
            onChange={(e) => onChange(e.target.checked ? [...value, category.id] : value.filter((id) => id !== category.id))}
          />
          <bdi>{categoryName(category, i18n.language as Lang)}</bdi>
        </label>
      ))}
    </div>
  );
}

export function CategoryFilter({ categories, value, onChange, inline = false }: {
  categories: CategoryRef[];
  value: number[];
  onChange: (ids: number[]) => void;
  inline?: boolean;
}) {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const menu = useRef<HTMLDetailsElement>(null);
  const id = useId();

  useEffect(() => {
    if (inline) return;
    const close = (e: Event) => {
      if (menu.current?.open && e.target instanceof Node && !menu.current.contains(e.target)) menu.current.open = false;
    };
    document.addEventListener('pointerdown', close);
    return () => document.removeEventListener('pointerdown', close);
  }, [inline]);

  if (inline) return <Options categories={categories} value={value} onChange={onChange} />;

  const only = value.length === 1 ? categories.find((c) => c.id === value[0]) : undefined;
  const summary = value.length === 0 ? t('allCats') : only ? categoryName(only, lang) : `${t('cat')} (${formatNumber(value.length, lang)})`;
  return (
    <details
      className="cat-menu"
      ref={menu}
      onKeyDown={(e) => {
        if (e.key === 'Escape' && menu.current?.open) {
          menu.current.open = false;
          menu.current.querySelector('summary')?.focus();
        }
      }}
      onBlur={(e) => {
        if (menu.current?.open && !menu.current.contains(e.relatedTarget as Node | null)) menu.current.open = false;
      }}
    >
      <summary aria-label={`${t('cat')}: ${summary}`} id={id}>{summary}</summary>
      <div className="cat-panel"><Options categories={categories} value={value} onChange={onChange} /></div>
    </details>
  );
}
