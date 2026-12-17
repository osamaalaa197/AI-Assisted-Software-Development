// Error state with Retry (ui-spec §5, §6; NFR-12): every query shows it when the server cannot be reached or fails.
import { useTranslation } from 'react-i18next';
import { errorKey } from '../api/errors';
import { Icon } from './Icon';
import './button.css';
import './empty-state.css';

export function ErrorState({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  const { t } = useTranslation();
  return (
    <div className="panel empty" role="alert">
      <Icon name="alert" />
      <strong>{t(errorKey(error))}</strong>
      <button type="button" className="btn" onClick={onRetry}>
        <Icon name="refresh" />
        {t('errors.retry')}
      </button>
    </div>
  );
}
