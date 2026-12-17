// Dialog (design-system catalogue; ui-spec §4, §13 RV-AR-02/04/13): a native modal <dialog> — focus moves in and stays
// inside, Esc or Cancel closes — with a title, the body (fields), Cancel and the primary button (red when destructive).
// Enter in a field submits the form = the primary action. On close focus goes back to the control that opened the
// dialog, or to the page heading when that control is gone or disabled. Prototype `dialog()`, `.dlg-b`, `.dlg-f`.
// Mounted = open: the screen renders it only while it is open (T-07 Q2, shared with SCR-09).
import { useEffect, useId, useRef, type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import './dialog.css';

type Props = {
  /** Text, or text with user values in <bdi> (ui-spec §13 bidi isolation). */
  title: ReactNode;
  submitLabel: string;
  onSubmit: () => void;
  onClose: () => void;
  danger?: boolean;
  /** While the request runs: the primary button is disabled, so Enter cannot send it twice. */
  busy?: boolean;
  children?: ReactNode;
};

export function Dialog({ title, submitLabel, onSubmit, onClose, danger = false, busy = false, children }: Props) {
  const { t } = useTranslation();
  const ref = useRef<HTMLDialogElement>(null);
  const titleId = useId();

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return undefined;
    const opener = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    if (!dialog.open) dialog.showModal();
    dialog.querySelector<HTMLElement>('input:not(:disabled), select:not(:disabled), textarea:not(:disabled)')?.focus();
    return () => {
      if (dialog.open) dialog.close();
      setTimeout(() => {
        if (dialog.isConnected) return; // re-mounted (React StrictMode): the dialog is still open
        if (opener?.isConnected && !opener.matches(':disabled')) opener.focus();
        else document.querySelector<HTMLElement>('main h1')?.focus();
      }, 0);
    };
  }, []);

  return (
    <dialog
      ref={ref}
      aria-labelledby={titleId}
      onCancel={(event) => {
        event.preventDefault(); // Esc: the screen unmounts the dialog, so state and DOM stay in step
        onClose();
      }}
    >
      <form
        method="dialog"
        noValidate
        onSubmit={(event) => {
          event.preventDefault();
          if (!busy) onSubmit();
        }}
      >
        <div className="dlg-b">
          <h2 id={titleId}>{title}</h2>
          <div>{children}</div>
        </div>
        <div className="dlg-f">
          <button className="btn" type="button" onClick={onClose}>{t('cancel')}</button>
          <button className={danger ? 'btn danger' : 'btn primary'} type="submit" disabled={busy}>{submitLabel}</button>
        </div>
      </form>
    </dialog>
  );
}
