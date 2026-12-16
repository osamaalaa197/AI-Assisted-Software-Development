// Catch-all 404 (RV-AR-14): explains itself and offers a way back. Prototype 404 in scrDetails().
import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';
import { EmptyState } from '../../shared/ui/EmptyState';

export function NotFoundPage() {
  const { t } = useTranslation();
  const title = t('notFound');
  const app = t('app');
  useEffect(() => {
    document.title = `${title} · ${app}`;
  }, [title, app]);
  return (
    <EmptyState page icon="search" title="404" text={title}
      action={<Link className="btn" to="/">{t('home')}</Link>} />
  );
}
