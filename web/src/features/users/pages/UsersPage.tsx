// SCR-10 Users (SCR-11 is its dialog) — empty state in T-03; the screen is converted from the G2 prototype (v1.4.4) by its own task.
import { useTranslation } from 'react-i18next';
import { Page } from '../../../shared/ui/Page';

export function UsersPage() {
  const { t } = useTranslation();
  return <Page title={t('users')} />;
}
