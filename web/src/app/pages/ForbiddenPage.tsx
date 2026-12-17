// 403 page (ui-spec §5): explains and links home. Prototype `forbidden()`.
import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';
import { EmptyState } from '../../shared/ui/EmptyState';

export function ForbiddenPage() {
  const { t } = useTranslation();
  const title = t('forbidden');
  const app = t('app');
  useEffect(() => {
    document.title = `${title} · ${app}`;
  }, [title, app]);
  return (
    <EmptyState page icon="lock" title={title} text={t('forbiddenSub')}
      action={<Link className="btn" to="/">{t('home')}</Link>} />
  );
}
