// SCR-01 Sign in — empty state in T-03, outside the app shell as in the prototype; converted by T-05.
import { useTranslation } from 'react-i18next';
import { Page } from '../../../shared/ui/Page';

export function SignInPage() {
  const { t } = useTranslation();
  return (
    <main className="login-main">
      <Page title={t('signin')} />
    </main>
  );
}
