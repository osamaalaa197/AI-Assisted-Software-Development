// The three status toggles (prototype `stChips`): pressed state, shape + colour + text (never colour alone).
import { useTranslation } from 'react-i18next';
import { STATUSES, STATUS_LABEL, type Status } from '../lib/filters';

export function StatusChips({ value, onChange }: { value: Status[]; onChange: (next: Status[]) => void }) {
  const { t } = useTranslation();
  return (
    <div className="chips" role="group" aria-label={t('status')}>
      {STATUSES.map((status) => (
        <button
          key={status}
          type="button"
          className="chip"
          aria-pressed={value.includes(status)}
          onClick={() => onChange(value.includes(status) ? value.filter((s) => s !== status) : [...value, status])}
        >
          <span className={`shape ${STATUS_LABEL[status]}`} aria-hidden="true" />
          {t(STATUS_LABEL[status])}
        </button>
      ))}
    </div>
  );
}
