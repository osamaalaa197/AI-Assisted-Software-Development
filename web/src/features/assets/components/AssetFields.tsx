// SCR-06 fields: name (counter), category, status tiles, notes (counter) — prototype `scrForm`, ui-spec §4 Field,
// §6 messages, RV-AR-13 (errors linked with aria-describedby). Controlled by the page; shared with T-10 / T-11.
import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { ErrorKey } from '../../../shared/api/errors';
import { categoryName, localDigits } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import { Field } from '../../../shared/ui/Field';
import { Icon } from '../../../shared/ui/Icon';
import { STATUSES, type CategoryOption } from '../api/assets';
import { NAME_MAX, NOTES_MAX, type Errors } from '../lib/assetForm';
import './asset-form.css';

export type FieldValues = { name: string; categoryId: string; status: string; notes: string };

type Props = {
  values: FieldValues;
  errors: Errors;
  categories: CategoryOption[];
  onChange: (patch: Partial<FieldValues>) => void;
};

function Message({ id, error }: { id: string; error: ErrorKey | undefined }) {
  const { t } = useTranslation();
  return <div className="err" id={id}>{error ? (<><Icon name="alert" />{t(error)}</>) : null}</div>;
}

export function AssetFields({ values, errors, categories, onChange }: Props) {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const categoryId = useId();
  const statusId = useId();
  const notesId = useId();
  const counter = (length: number, max: number) => localDigits(`${length}/${max}`, lang);
  const error = (key: ErrorKey | undefined) => (key ? t(key) : undefined);

  return (
    <>
      <Field label={t('name')} required value={values.name} counter={counter(values.name.length, NAME_MAX)}
        error={error(errors.name)} autoComplete="off" onChange={(event) => onChange({ name: event.target.value })} />

      <div className={errors.categoryId ? 'field has-err' : 'field'}>
        <label htmlFor={categoryId}>
          {t('cat')}
          <span className="req" aria-hidden="true">*</span>
        </label>
        <select id={categoryId} required value={values.categoryId} aria-invalid={errors.categoryId ? true : undefined}
          aria-describedby={errors.categoryId ? `${categoryId}-e` : undefined}
          onChange={(event) => onChange({ categoryId: event.target.value })}>
          <option value="">—</option>
          {categories.map((c) => <option key={c.id} value={c.id}>{categoryName(c, lang)}</option>)}
        </select>
        <Message id={`${categoryId}-e`} error={errors.categoryId} />
      </div>

      <fieldset className={errors.status ? 'field has-err tiles' : 'field tiles'}
        aria-describedby={errors.status ? `${statusId}-e` : undefined}>
        <legend className="lbl">
          {t('status')}
          <span className="req" aria-hidden="true">*</span>
        </legend>
        <div className="st-pick">
          {STATUSES.map(({ value, label }) => (
            <label key={value}>
              <input type="radio" name="status" value={value} checked={values.status === value}
                onChange={() => onChange({ status: value })} />
              <span className={`shape ${label}`} aria-hidden="true" />
              {t(label)}
            </label>
          ))}
        </div>
        <Message id={`${statusId}-e`} error={errors.status} />
      </fieldset>

      <div className={errors.notes ? 'field has-err' : 'field'}>
        <label htmlFor={notesId}>
          {t('notes')}
          <span className="counter num-t">{counter(values.notes.length, NOTES_MAX)}</span>
        </label>
        <textarea id={notesId} rows={3} value={values.notes} aria-invalid={errors.notes ? true : undefined}
          aria-describedby={errors.notes ? `${notesId}-e` : undefined}
          onChange={(event) => onChange({ notes: event.target.value })} />
        <Message id={`${notesId}-e`} error={errors.notes} />
      </div>
    </>
  );
}
