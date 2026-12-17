// Delete category confirmation (SCR-09; design-system "Destructive confirm": dialog naming the item, danger primary,
// Enter = confirm). When the server refuses with CATEGORY_IN_USE — e.g. only archived assets use it, which the
// list's active count does not show — the dialog stays open with the message and the count (task-specs T-06 Q9).
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { ApiError } from '../../../shared/api/client';
import { errorKey } from '../../../shared/api/errors';
import { categoryName } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import { Dialog } from '../../../shared/ui/Dialog';
import '../../../shared/ui/note.css';
import { CATEGORIES_KEY, deleteCategory, type Category } from '../api/categories';

export function DeleteCategoryDialog({ category, opener, onClose }: {
  category: Category;
  opener: HTMLElement | null;
  onClose: () => void;
}) {
  const { t, i18n } = useTranslation();
  const queryClient = useQueryClient();
  const remove = useMutation({
    mutationFn: () => deleteCategory(category.id),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: CATEGORIES_KEY });
      onClose();
    },
    onError: (error) => {
      if (error instanceof ApiError && error.problem?.code === 'CATEGORY_IN_USE') {
        void queryClient.invalidateQueries({ queryKey: CATEGORIES_KEY });
      }
    },
  });

  const error = remove.error;
  const message = error instanceof ApiError && error.problem?.code === 'CATEGORY_IN_USE'
    ? t('errors.CATEGORY_IN_USE', { n_assets: t('assets', { count: error.problem.count ?? 0 }) })
    : error ? t(errorKey(error)) : undefined;

  return (
    <Dialog title={t('delCatQ')} submitLabel={t('del')} danger busy={remove.isPending} onSubmit={() => remove.mutate()} onClose={onClose} opener={opener}>
      <p className="dlg-item"><strong><bdi>{categoryName(category, i18n.language as Lang)}</bdi></strong></p>
      {message ? <div className="note err-n" role="alert">{message}</div> : null}
    </Dialog>
  );
}
