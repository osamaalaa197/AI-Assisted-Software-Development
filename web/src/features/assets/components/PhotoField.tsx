// Photo field (ui-spec §4, RV-AR-13/-28): "Choose photo" (+ "Take photo" on mobile, FR-16), preview, Remove — all
// buttons, Enter/Space open the file chooser; after Remove focus goes to "Choose photo"; the error text is linked
// with aria-describedby and announced (role="alert"). The preview is read with FileReader as a `data:` URL
// (ADR-006: img-src 'self' data:, no blob:). The picked file is checked by the page (type, size).
import { useEffect, useId, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { ErrorKey } from '../../../shared/api/errors';
import { Icon } from '../../../shared/ui/Icon';
import '../../../shared/ui/button.css';
import './asset-form.css';

type Props = {
  /** The file picked in this session (replaces the saved photo on save). */
  file: File | null;
  /** URL of the saved photo's thumbnail, when the asset has one and it was not removed. */
  savedUrl: string | null;
  error: ErrorKey | undefined;
  onPick: (file: File) => void;
  onRemove: () => void;
};

export function PhotoField({ file, savedUrl, error, onPick, onRemove }: Props) {
  const { t } = useTranslation();
  const errorId = useId();
  const choose = useRef<HTMLButtonElement>(null);
  const gallery = useRef<HTMLInputElement>(null);
  const camera = useRef<HTMLInputElement>(null);
  // The preview belongs to the file it was read from, so a stale read never shows under a newer pick.
  const [read, setRead] = useState<{ file: File; url: string } | null>(null);
  const preview = file && read?.file === file ? read.url : null;

  useEffect(() => {
    if (!file) return undefined;
    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === 'string') setRead({ file, url: reader.result });
    };
    reader.readAsDataURL(file);
    return () => reader.abort();
  }, [file]);

  const picked = (event: React.ChangeEvent<HTMLInputElement>) => {
    const next = event.target.files?.[0];
    event.target.value = ''; // the same file can be chosen again after Remove
    if (next) onPick(next);
  };
  const image = file ? preview : savedUrl;
  const has = Boolean(file || savedUrl);

  return (
    <div className={error ? 'field has-err' : 'field'}>
      <span className="lbl">{t('photo')}</span>
      <div className="drop">
        <div className="thumb">{image ? <img src={image} alt={t('photo')} /> : <Icon name="tag" />}</div>
        <div>
          <div className="help">{t('photoHint')}</div>
          <div className="acts">
            <button type="button" ref={choose} className="btn sm" aria-describedby={error ? errorId : undefined}
              onClick={() => gallery.current?.click()}>
              {t('choosePhoto')}
            </button>
            <input ref={gallery} type="file" accept="image/jpeg,image/png" className="vh" tabIndex={-1} aria-hidden="true"
              data-testid="photo-input" onChange={picked} />
            <button type="button" className="btn sm show-m" onClick={() => camera.current?.click()}>{t('takePhoto')}</button>
            <input ref={camera} type="file" accept="image/jpeg,image/png" capture="environment" className="vh" tabIndex={-1}
              aria-hidden="true" onChange={picked} />
            {has ? (
              <button type="button" className="btn sm link" onClick={() => {
                onRemove();
                choose.current?.focus();
              }}>
                {t('removePhoto')}
              </button>
            ) : null}
          </div>
        </div>
      </div>
      <div className="err" id={errorId} role={error ? 'alert' : undefined}>
        {error ? (<><Icon name="alert" />{t(error)}</>) : null}
      </div>
    </div>
  );
}
