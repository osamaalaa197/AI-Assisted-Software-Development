// Add / edit category dialog (SCR-09, prototype `scrCategories` form): both names required, Arabic RTL and English
// LTR. The server is the one place that checks the names (task-specs T-06 Q10): its field errors (REQUIRED,
// MAX_LENGTH, CATEGORY_NAME_TAKEN) appear under the field that has them and focus moves to the first such field.
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ApiError } from '../../../shared/api/client';
import { errorKey } from '../../../shared/api/errors';
import { Dialog } from '../../../shared/ui/Dialog';
import { Field } from '../../../shared/ui/Field';
import '../../../shared/ui/note.css';
import { CATEGORIES_KEY, createCategory, updateCategory, type Category, type CategoryNames } from '../api/categories';

const FIELDS = ['nameAr', 'nameEn'] as const;
type FieldName = (typeof FIELDS)[number];

export function CategoryFormDialog({ category, opener, onClose, onSaved }: {
  category: Category | null;
  opener: HTMLElement | null;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const [names, setNames] = useState<CategoryNames>({ nameAr: category?.nameAr ?? '', nameEn: category?.nameEn ?? '' });
  const form = useRef<HTMLDivElement>(null);
  const save = useMutation({
    mutationFn: (values: CategoryNames) => (category ? updateCategory(category.id, values) : createCategory(values)),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: CATEGORIES_KEY });
      onSaved();
    },
  });

  const error = save.error;
  const fieldError = (field: FieldName) =>
    error instanceof ApiError && error.problem?.errors?.[field] ? t(errorKey(error, field)) : undefined;
  const generalError = error && !FIELDS.some((f) => fieldError(f)) ? t(errorKey(error)) : undefined;

  useEffect(() => {
    if (save.isError) form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus();
  }, [save.isError, save.error]);

  return (
    <Dialog
      title={category ? t('editCat') : t('addCat')}
      submitLabel={t('saveC')}
      busy={save.isPending}
      onSubmit={() => save.mutate(names)}
      onClose={onClose}
      opener={opener}
    >
      <div ref={form}>
        <Field
          label={t('nameAr')}
          dir="rtl"
          required
          value={names.nameAr}
          error={fieldError('nameAr')}
          onChange={(e) => setNames({ ...names, nameAr: e.target.value })}
        />
        <Field
          label={t('nameEn')}
          dir="ltr"
          required
          value={names.nameEn}
          error={fieldError('nameEn')}
          onChange={(e) => setNames({ ...names, nameEn: e.target.value })}
        />
        {generalError ? <div className="note err-n" role="alert">{generalError}</div> : null}
      </div>
    </Dialog>
  );
}
