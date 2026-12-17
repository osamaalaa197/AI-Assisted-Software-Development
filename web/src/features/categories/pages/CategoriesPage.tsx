// SCR-09 Categories, converted from the G2 prototype (v1.4.4) `scrCategories` (FR-17–FR-19; task-specs T-06):
// table of Arabic name, English name, active asset count and the row's Edit / Delete buttons, whose accessible
// names carry the category's name. Delete is disabled while active assets use the category, with the reason under
// it (prototype); the server still refuses any use, archived included (R-04). Names are rendered as text in <bdi>.
import { useQuery } from '@tanstack/react-query';
import { useCallback, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { categoryName, formatNumber } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import '../../../shared/ui/button.css';
import { ErrorState } from '../../../shared/ui/ErrorState';
import { Icon } from '../../../shared/ui/Icon';
import { Page } from '../../../shared/ui/Page';
import '../../../shared/ui/table.css';
import { Toast, toastOf, type ToastMessage } from '../../../shared/ui/Toast';
import { CATEGORIES_KEY, fetchCategories, type Category } from '../api/categories';
import { CategoryFormDialog } from '../components/CategoryFormDialog';
import './categories.css';
import { DeleteCategoryDialog } from '../components/DeleteCategoryDialog';

/** The open dialog and the button that opened it (focus returns there, RV-AR-02). */
type Open = { kind: 'form'; category: Category | null; opener: HTMLElement } | { kind: 'delete'; category: Category; opener: HTMLElement } | null;

export function CategoriesPage() {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const categories = useQuery({ queryKey: CATEGORIES_KEY, queryFn: fetchCategories });
  const [open, setOpen] = useState<Open>(null);
  const [toast, setToast] = useState<ToastMessage | null>(null);
  const close = useCallback(() => setOpen(null), []);
  const hideToast = useCallback(() => setToast(null), []);

  const add = (
    <button type="button" className="btn primary" onClick={(e) => setOpen({ kind: 'form', category: null, opener: e.currentTarget })}>
      <Icon name="plus" />
      {t('addCat')}
    </button>
  );

  return (
    <Page title={t('categories')} actions={add}>
      {categories.isError ? <ErrorState error={categories.error} onRetry={() => void categories.refetch()} /> : null}
      {categories.data ? (
        <table>
          <thead>
            <tr>
              <th scope="col">{t('nameAr')}</th>
              <th scope="col">{t('nameEn')}</th>
              <th scope="col">{t('count')}</th>
              <td className="actions-col" />
            </tr>
          </thead>
          <tbody>
            {categories.data.map((category) => {
              const name = categoryName(category, lang);
              const inUse = category.assetCount > 0;
              const reasonId = `iu${category.id}`;
              return (
                <tr key={category.id}>
                  <td><bdi>{category.nameAr}</bdi></td>
                  <td><bdi dir="ltr">{category.nameEn}</bdi></td>
                  <td className="num-t">{formatNumber(category.assetCount, lang)}</td>
                  <td className="row-actions">
                    <button type="button" className="btn sm" aria-label={`${t('edit')}: ${name}`}
                      onClick={(e) => setOpen({ kind: 'form', category, opener: e.currentTarget })}>
                      <Icon name="edit" />
                      <span className="hide-m">{t('edit')}</span>
                    </button>{' '}
                    <button type="button" className="btn sm ghost-danger" aria-label={`${t('del')}: ${name}`}
                      disabled={inUse} aria-describedby={inUse ? reasonId : undefined}
                      onClick={(e) => setOpen({ kind: 'delete', category, opener: e.currentTarget })}>
                      <Icon name="trash" />
                      <span className="hide-m">{t('del')}</span>
                    </button>
                    {inUse ? (
                      <div className="help" id={reasonId}>{t('inUse', { n: t('assets', { count: category.assetCount }) })}</div>
                    ) : null}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      ) : null}
      {open?.kind === 'form' ? (
        <CategoryFormDialog category={open.category} opener={open.opener} onClose={close} onSaved={() => { setOpen(null); setToast(toastOf(t('catSaved'))); }} />
      ) : null}
      {open?.kind === 'delete' ? <DeleteCategoryDialog category={open.category} opener={open.opener} onClose={close} /> : null}
      <Toast message={toast} onDone={hideToast} />
    </Page>
  );
}
