// SCR-06 / SCR-08 location panel (ui-spec §4 Map picker): the map, the coordinates and the message under it.
// Part 1 gives the panel its label, coordinates and the "select the location" message (TC-039); part 2 adds the map.
import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { ErrorKey } from '../../../shared/api/errors';
import { Icon } from '../../../shared/ui/Icon';
import './asset-form.css';

export type Location = { lat: number; lng: number };

type Props = {
  value: Location | null;
  error: ErrorKey | undefined;
};

export function LocationPicker({ value, error }: Props) {
  const { t } = useTranslation();
  const errorId = useId();
  return (
    <>
      <span className="lbl">
        {t('location')}
        <span className="req" aria-hidden="true">*</span>
      </span>
      <div className="map-hint">
        <div id="pickmap" tabIndex={0} aria-label={t('tapMap')} aria-invalid={error ? true : undefined}
          aria-describedby={error ? errorId : undefined} />
      </div>
      <div className="loc-row">
        <span className="coords num-t" dir="ltr">{value ? `${value.lat.toFixed(6)}, ${value.lng.toFixed(6)}` : ''}</span>
      </div>
      <div className="err" id={errorId} role={error ? 'alert' : undefined}>
        {error ? (<><Icon name="alert" />{t(error)}</>) : null}
      </div>
    </>
  );
}
