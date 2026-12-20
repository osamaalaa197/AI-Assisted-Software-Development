// Registration date range (FR-29, TC-057): two text fields typed as DD/MM/YYYY in any accepted form and any digits,
// validated on leaving the field (blur or Enter). A date that does not exist → «Enter the date as DD/MM/YYYY»;
// from after to → the ui-spec §6 "Date range" text on the field just changed, and nothing is applied.
import { useId, useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { Lang } from '../../../shared/lib/i18n';
import { isoToTyped, typedDateToIso } from '../lib/dates';

type Key = 'from' | 'to';

export function DateRangeFields({ from, to, onChange }: { from: string; to: string; onChange: (range: { from: string; to: string }) => void }) {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const base = useId();
  const value = { from, to };
  const [text, setText] = useState({ from: isoToTyped(from, lang), to: isoToTyped(to, lang) });
  const [error, setError] = useState<Record<Key, string>>({ from: '', to: '' });

  // Show the canonical form when the applied value or the language changes (chip removed, "Clear filters").
  const applied = `${from}|${to}|${lang}`;
  const [seen, setSeen] = useState(applied);
  if (seen !== applied) {
    setSeen(applied);
    setText({ from: isoToTyped(from, lang), to: isoToTyped(to, lang) });
    setError({ from: '', to: '' });
  }

  const commit = (key: Key) => {
    const iso = typedDateToIso(text[key]);
    if (iso === null) return setError((e) => ({ ...e, [key]: t('errors.INVALID_DATE') }));
    const next = { ...value, [key]: iso };
    if (next.from && next.to && next.from > next.to) return setError((e) => ({ ...e, [key]: t('errors.INVALID_VALUE.dateRange') }));
    setError({ from: '', to: '' });
    if (iso !== value[key]) onChange(next);
    else setText((current) => ({ ...current, [key]: isoToTyped(iso, lang) }));
  };

  return (
    <>
      {(['from', 'to'] as const).map((key) => {
        const id = `${base}-${key}`;
        return (
          <div key={key} className="date-field">
            <label htmlFor={id}>{t(key)}</label>
            <input
              id={id}
              type="text"
              inputMode="numeric"
              autoComplete="off"
              dir="ltr"
              placeholder={t('datePh')}
              value={text[key]}
              aria-invalid={error[key] ? true : undefined}
              aria-describedby={`${id}-e`}
              onChange={(e) => setText((current) => ({ ...current, [key]: e.target.value }))}
              onBlur={() => commit(key)}
              onKeyDown={(e) => {
                if (e.key === 'Enter') {
                  e.preventDefault();
                  commit(key);
                }
              }}
            />
            <span className="err" id={`${id}-e`}>{error[key]}</span>
          </div>
        );
      })}
    </>
  );
}
