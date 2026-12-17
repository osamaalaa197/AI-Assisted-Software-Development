// SCR-10 Users (SCR-11 is its dialogs), converted from the G2 prototype (v1.4.4) `scrUsers`: every user with full name,
// username (hidden on phones), role, status and the row actions Edit, Deactivate/Reactivate and Password. Row buttons
// carry the user's name in their accessible name (RV-AR-27, T-07 Q9a); on your own row Deactivate is disabled with
// the reason (FR-07). Deactivate needs no confirmation (prototype, Q9e); its errors are an error toast (Q9b); the
// only success toast is «Password updated» (Q9c). User text is rendered as text in <bdi> (TC-065, ui-spec §13).
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback, useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { ErrorKey } from '../../../shared/api/errors';
import { initials } from '../../../shared/lib/text';
import { ErrorState } from '../../../shared/ui/ErrorState';
import { Icon } from '../../../shared/ui/Icon';
import { Page } from '../../../shared/ui/Page';
import { Toast, toastOf, type ToastMessage } from '../../../shared/ui/Toast';
import { listUsers, setActive, USERS_KEY, type User } from '../api/users';
import { PasswordDialog } from '../components/PasswordDialog';
import { UserDialog } from '../components/UserDialog';
import { placeError } from '../lib/userErrors';
import './users.css';

type Open = { kind: 'add' } | { kind: 'edit'; user: User } | { kind: 'password'; user: User } | null;

type Props = {
  /** The signed-in admin's id (from the app's session), to mark and protect their own row (FR-07). */
  selfId: number | null;
  /** Called after your own row changed, so the header shows the new name. */
  onSelfChanged?: () => void;
};

export function UsersPage({ selfId, onSelfChanged }: Props) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const users = useQuery({ queryKey: USERS_KEY, queryFn: listUsers });
  const [open, setOpen] = useState<Open>(null);
  const [toast, setToast] = useState<ToastMessage | null>(null);
  const clearToast = useCallback(() => setToast(null), []);
  const fail = useCallback((key: ErrorKey) => setToast(toastOf(t(key), 'error')), [t]);
  const refresh = () => queryClient.invalidateQueries({ queryKey: USERS_KEY });

  const toggle = useMutation({
    mutationFn: (user: User) => setActive(user.id, !user.isActive),
    onSuccess: refresh,
    onError: (error) => {
      const placed = placeError(error);
      if (placed.toast) fail(placed.toast);
      else if (placed.fields.role) fail(placed.fields.role); // LAST_ACTIVE_ADMIN / SELF_DEACTIVATE on the row
    },
  });

  const saved = (user: User) => {
    setOpen(null);
    void refresh();
    if (user.id === selfId) onSelfChanged?.();
  };

  return (
    <Page
      title={t('users')}
      actions={
        <button type="button" className="btn primary" onClick={() => setOpen({ kind: 'add' })}>
          <Icon name="plus" />
          {t('addUser')}
        </button>
      }
    >
      {users.isError ? (
        <ErrorState error={users.error} onRetry={() => void users.refetch()} />
      ) : (
        <>
          <table className="users-table" aria-busy={users.isPending}>
            <thead>
              <tr>
                <th>{t('fullName')}</th>
                <th className="hide-m">{t('username')}</th>
                <th>{t('role')}</th>
                <th>{t('status')}</th>
                <th className="actions-col" />
              </tr>
            </thead>
            <tbody>
              {(users.data ?? []).map((user) => {
                const self = user.id === selfId;
                const toggleLabel = user.isActive ? t('deactivate') : t('activate');
                return (
                  <tr key={user.id}>
                    <td>
                      <div className="user-name">
                        <span className="avatar" aria-hidden="true">{initials(user.fullName)}</span>
                        <span>
                          <bdi>{user.fullName}</bdi>
                          {self ? <> <span className="help">({t('you')})</span></> : null}
                        </span>
                      </div>
                    </td>
                    <td className="hide-m"><bdi dir="ltr">{user.username}</bdi></td>
                    <td>{t(user.role)}</td>
                    <td>
                      <span className={user.isActive ? 'badge GOOD' : 'badge off'}>{user.isActive ? t('active') : t('inactive')}</span>
                    </td>
                    <td className="row-actions">
                      <button type="button" className="btn sm" aria-label={`${t('edit')}: ${user.fullName}`}
                        onClick={() => setOpen({ kind: 'edit', user })}>
                        <Icon name="edit" />
                        <span className="hide-m">{t('edit')}</span>
                      </button>
                      <button type="button" className="btn sm" aria-label={`${toggleLabel}: ${user.fullName}`}
                        disabled={self || (toggle.isPending && toggle.variables.id === user.id)} title={self ? t('self') : undefined}
                        onClick={() => toggle.mutate(user)}>
                        <Icon name={user.isActive ? 'pause' : 'play'} />
                        <span className="hide-m">{toggleLabel}</span>
                      </button>
                      <button type="button" className="btn sm" aria-label={`${t('setPw')}: ${user.fullName}`}
                        onClick={() => setOpen({ kind: 'password', user })}>
                        <Icon name="key" />
                        <span className="hide-m">{t('setPw')}</span>
                      </button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
          <p className="help users-note">{t('self')}.</p>
        </>
      )}

      {open?.kind === 'add' || open?.kind === 'edit' ? (
        <UserDialog user={open.kind === 'edit' ? open.user : null} self={open.kind === 'edit' && open.user.id === selfId}
          onClose={() => setOpen(null)} onSaved={saved} onFailed={fail} />
      ) : null}
      {open?.kind === 'password' ? (
        <PasswordDialog user={open.user} onClose={() => setOpen(null)} onFailed={fail}
          onSaved={() => {
            setOpen(null);
            setToast(toastOf(t('pwSet')));
            if (open.user.id === selfId) onSelfChanged?.(); // your own sessions ended (T-07 Q6): back to sign-in
          }} />
      ) : null}
      <Toast message={toast} onDone={clearToast} />
    </Page>
  );
}
