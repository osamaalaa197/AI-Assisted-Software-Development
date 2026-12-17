// Toast (design-system catalogue; ui-spec §4): the result of an action, success or error, top-end on desktop and
// bottom on mobile, 4 s. The live region (role="status") is always in the page so screen readers announce each
// message. Prototype `toast()`, `.toast`. Text only (rendered as text, never HTML — TC-065).
import { useEffect } from 'react';
import { Icon } from './Icon';
import './toast.css';

export type ToastMessage = { text: string; kind: 'success' | 'error'; id: number };

export const TOAST_MS = 4000;

let nextId = 1;
/** A new message (a new id, so the same text twice is shown twice). */
export const toastOf = (text: string, kind: ToastMessage['kind'] = 'success'): ToastMessage => ({ text, kind, id: nextId++ });

export function Toast({ message, onDone }: { message: ToastMessage | null; onDone: () => void }) {
  useEffect(() => {
    if (!message) return undefined;
    const timer = setTimeout(onDone, TOAST_MS);
    return () => clearTimeout(timer);
  }, [message, onDone]);

  return (
    <div role="status" className="toast-region">
      {message ? (
        <div key={message.id} className={message.kind === 'error' ? 'toast err' : 'toast'}>
          <Icon name={message.kind === 'error' ? 'alert' : 'check'} />
          <span>{message.text}</span>
        </div>
      ) : null}
    </div>
  );
}
