// Category filter (prototype `catSelect`): one category at a time; the API takes several ids, so a shared URL that
// carries more shows each as a removable chip and the select shows "All categories" until one is picked.
import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { categoryName } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import type { CategoryRef } from '../api/assets';

export function CategorySelect({ categories, value, onChange }: { categories: CategoryRef[]; value: number[]; onChange: (ids: number[]) => void }) {
  const { t, i18n } = useTranslation();
  const id = useId();
  return (
    <select id={id} aria-label={t('cat')} value={value.length === 1 ? String(value[0]) : ''} onChange={(e) => onChange(e.target.value ? [Number(e.target.value)] : [])}>
      <option value="">{t('allCats')}</option>
      {categories.map((category) => (
        <option key={category.id} value={category.id}>{categoryName(category, i18n.language as Lang)}</option>
      ))}
    </select>
  );
}
