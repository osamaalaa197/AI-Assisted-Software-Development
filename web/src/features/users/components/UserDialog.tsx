// SCR-11 Add / edit user, converted from the G2 prototype (v1.4.4) `scrUsers` form: full name, username (LTR), role,
// and the password on create. The browser checks only what the prototype checks — required fields and the 8-character
// password (T-07 Q9d); the server decides the rest and its codes are shown under their field (Q9b). Your own row: the
// role cannot change (FR-07), shown disabled with the reason.
import { useMutation } from '@tanstack/react-query';
import { useEffect, useId, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { ErrorKey } from '../../../shared/api/errors';
import { Dialog } from '../../../shared/ui/Dialog';
import { Field } from '../../../shared/ui/Field';
import { Icon } from '../../../shared/ui/Icon';
import { createUser, updateUser, type Role, type User } from '../api/users';
import { placeError, type FieldName } from '../lib/userErrors';

type Props = {
  /** null = add a user. */
  user: User | null;
  self: boolean;
  onClose: () => void;
  onSaved: (user: User) => void;
  onFailed: (message: ErrorKey) => void;
};

export function UserDialog({ user, self, onClose, onSaved, onFailed }: Props) {
  const { t } = useTranslation();
  const roleId = useId();
  const root = useRef<HTMLDivElement>(null);
  const [fullName, setFullName] = useState(user?.fullName ?? '');
  const [username, setUsername] = useState(user?.username ?? '');
  const [role, setRole] = useState<Role>(user?.role ?? 'VIEWER');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<Partial<Record<FieldName, string>>>({});
  const [focusError, setFocusError] = useState(0);

  // Prototype: after a failed save, focus goes to the first field with an error (RV-AR-13).
  useEffect(() => {
    if (focusError) root.current?.closest('dialog')?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus();
  }, [focusError]);

  const save = useMutation({
    mutationFn: () => {
      const input = { fullName: fullName.trim(), username: username.trim(), role };
      return user ? updateUser(user.id, input) : createUser({ ...input, password });
    },
    onSuccess: onSaved,
    onError: (error) => {
      const placed = placeError(error);
      setErrors(Object.fromEntries(Object.entries(placed.fields).map(([field, key]) => [field, t(key)])));
      setFocusError((n) => n + 1);
      if (placed.toast) onFailed(placed.toast);
    },
  });

  const submit = () => {
    const required = t('errors.REQUIRED.general');
    const found: Partial<Record<FieldName, string>> = {};
    if (!fullName.trim()) found.fullName = required;
    if (!username.trim()) found.username = required;
    if (!user) {
      if (!password) found.password = required;
      else if (password.length < 8) found.password = t('pwMin');
    }
    setErrors(found);
    if (Object.keys(found).length > 0) {
      setFocusError((n) => n + 1);
      return;
    }
    save.mutate();
  };

  return (
    <Dialog title={user ? t('editUser') : t('addUser')} submitLabel={t('saveC')} busy={save.isPending} onSubmit={submit} onClose={onClose}>
      <div ref={root}>
        <Field label={t('fullName')} required value={fullName} error={errors.fullName}
          onChange={(event) => setFullName(event.target.value)} />
        <Field label={t('username')} required dir="ltr" autoComplete="off" value={username} error={errors.username}
          onChange={(event) => setUsername(event.target.value)} />
        <div className={errors.role ? 'field has-err' : 'field'}>
          <label htmlFor={roleId}>
            {t('role')}
            <span className="req" aria-hidden="true">*</span>
          </label>
          <select id={roleId} value={role} disabled={self} required aria-invalid={errors.role ? true : undefined}
            aria-describedby={[self ? `${roleId}-h` : '', errors.role ? `${roleId}-e` : ''].filter(Boolean).join(' ') || undefined}
            onChange={(event) => setRole(event.target.value as Role)}>
            <option value="VIEWER">{t('VIEWER')}</option>
            <option value="ADMIN">{t('ADMIN')}</option>
          </select>
          {self ? <div className="help" id={`${roleId}-h`}>{t('self')}</div> : null}
          <div className="err" id={`${roleId}-e`}>{errors.role ? (<><Icon name="alert" />{errors.role}</>) : null}</div>
        </div>
        {user ? null : (
          <Field label={t('password')} required type="password" dir="ltr" autoComplete="new-password" help={t('pwMin')}
            value={password} error={errors.password} onChange={(event) => setPassword(event.target.value)} />
        )}
      </div>
    </Dialog>
  );
}
