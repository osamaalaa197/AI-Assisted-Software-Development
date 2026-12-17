// SCR-11 Set password, converted from the G2 prototype (v1.4.4): «Password: <full name>», one field with the
// 8-character hint; the browser checks the length as the prototype does, the server decides (FR-06, T-07 Q9d).
import { useMutation } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { ErrorKey } from '../../../shared/api/errors';
import { Dialog } from '../../../shared/ui/Dialog';
import { Field } from '../../../shared/ui/Field';
import { setPassword, type User } from '../api/users';
import { placeError } from '../lib/userErrors';

type Props = { user: User; onClose: () => void; onSaved: () => void; onFailed: (message: ErrorKey) => void };

export function PasswordDialog({ user, onClose, onSaved, onFailed }: Props) {
  const { t } = useTranslation();
  const root = useRef<HTMLDivElement>(null);
  const [password, setValue] = useState('');
  const [error, setError] = useState<string | undefined>();
  const [focusError, setFocusError] = useState(0);

  useEffect(() => {
    if (focusError) root.current?.querySelector<HTMLElement>('input')?.focus();
  }, [focusError]);

  const save = useMutation({
    mutationFn: () => setPassword(user.id, password),
    onSuccess: onSaved,
    onError: (failure) => {
      const placed = placeError(failure);
      setError(placed.fields.password ? t(placed.fields.password) : undefined);
      setFocusError((n) => n + 1);
      if (placed.toast) onFailed(placed.toast);
    },
  });

  const submit = () => {
    if (password.length < 8) {
      setError(t('pwMin'));
      setFocusError((n) => n + 1);
      return;
    }
    setError(undefined);
    save.mutate();
  };

  return (
    <Dialog title={<>{t('setPw')}: <bdi>{user.fullName}</bdi></>} submitLabel={t('saveC')} busy={save.isPending}
      onSubmit={submit} onClose={onClose}>
      <div ref={root} className="pw-field">
        <Field label={t('newPw')} required type="password" dir="ltr" autoComplete="new-password" help={t('pwMin')}
          value={password} error={error} onChange={(event) => setValue(event.target.value)} />
      </div>
    </Dialog>
  );
}
