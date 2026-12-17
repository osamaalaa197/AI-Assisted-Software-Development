// SCR-01 Sign in (FR-01), converted from the prototype's scrLogin() (G2 v1.4.4) — outside the app shell. The demo
// hint and theme switch of the prototype are left out (prototype-only; the shell has no theme switch, T-03).
// Blank fields are stopped here (ui-spec §6 "Required", focus on the field); every other check is the server's
// (T-04): INVALID_CREDENTIALS, 429 and network errors show their ui-spec §6 texts. After sign-in the user goes to
// the same-origin return URL or the dashboard (TC-005); a user who is already signed in goes there at once.
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useEffect, useId, useRef, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { Navigate, useNavigate, useSearchParams } from 'react-router';
import { errorKey } from '../../../shared/api/errors';
import { setLang, type Lang } from '../../../shared/lib/i18n';
import { Icon } from '../../../shared/ui/Icon';
import { login, ME_KEY } from '../api/auth';
import { isSignedOut, useMe } from '../hooks/useMe';
import { safeReturnUrl } from '../lib/returnUrl';
import '../../../shared/ui/brand.css';
import '../../../shared/ui/button.css';
import '../../../shared/ui/field.css';
import '../../../shared/ui/note.css';
import './sign-in.css';

type FieldName = 'username' | 'password';

/** The prototype's background art: contour lines and a few asset points. */
function SideArt() {
  return (
    <svg className="art" viewBox="0 0 400 600" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
      <g fill="none" stroke="currentColor" strokeWidth="1">
        {Array.from({ length: 14 }, (_, i) => (
          <path key={i} d={`M-20 ${40 + i * 44} C 80 ${10 + i * 44}, 160 ${90 + i * 44}, 240 ${50 + i * 44} S 380 ${20 + i * 44}, 440 ${60 + i * 44}`} />
        ))}
      </g>
      <g fill="currentColor">
        {[[90, 140], [250, 210], [170, 330], [300, 420], [120, 480]].map(([x, y]) => <circle key={`${x}-${y}`} cx={x} cy={y} r="5" />)}
      </g>
    </svg>
  );
}

function Brand({ className = 'brand' }: { className?: string }) {
  const { t } = useTranslation();
  return (
    <div className={className}>
      <span className="mark"><Icon name="pin" /></span>
      <span>{t('app')}</span>
    </div>
  );
}

export function SignInPage() {
  const { t, i18n } = useTranslation();
  const id = useId();
  const [params] = useSearchParams();
  const target = safeReturnUrl(params.get('returnUrl'));
  const me = useMe();
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const fields = { username: useRef<HTMLInputElement>(null), password: useRef<HTMLInputElement>(null) };
  const [message, setMessage] = useState<string | null>(null);
  const [invalid, setInvalid] = useState<FieldName | null>(null);
  const lang = i18n.language as Lang;
  const other: Lang = lang === 'ar' ? 'en' : 'ar';

  const title = t('signin');
  const app = t('app');
  useEffect(() => {
    document.title = `${title} · ${app}`;
  }, [title, app]);

  const signIn = useMutation({
    mutationFn: ({ username, password }: Record<FieldName, string>) => login(username, password),
    meta: { ownErrors: true }, // a 403 here is the Origin check (T-04 Q2): its message, not the 403 page
    onSuccess: async () => {
      // The session check runs again for the new session; the fresh XSRF-TOKEN cookie is read on the next write.
      queryClient.removeQueries({ queryKey: ME_KEY });
      await navigate(target, { replace: true });
    },
    onError: (error) => setMessage(t(errorKey(error))),
  });

  // A failed re-check keeps the last user in `data`: a 401 after it still means signed out.
  if (me.data && !isSignedOut(me)) return <Navigate to={target} replace />;

  const onSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    for (const name of ['username', 'password'] as const) {
      if (!fields[name].current?.value.trim()) {
        setInvalid(name);
        setMessage(t('required'));
        fields[name].current?.focus();
        return;
      }
    }
    setInvalid(null);
    setMessage(null);
    signIn.mutate({ username: fields.username.current!.value, password: fields.password.current!.value });
  };

  const field = (name: FieldName, type: string, autoComplete: string) => (
    <div className={invalid === name ? 'field has-err' : 'field'}>
      <label htmlFor={`${id}-${name}`}>{t(name)}</label>
      <input ref={fields[name]} id={`${id}-${name}`} name={name} type={type} autoComplete={autoComplete} dir="ltr"
        aria-invalid={invalid === name ? true : undefined} aria-describedby={invalid === name ? `${id}-msg` : undefined} />
    </div>
  );

  return (
    <div className="login-wrap">
      <aside className="login-side">
        <SideArt />
        <Brand />
        <div>
          <h2>{t('sideTitle')}</h2>
          <p>{t('sideText')}</p>
        </div>
      </aside>
      <main className="login-main">
        <form className="login-form" noValidate onSubmit={onSubmit}>
          <Brand className="brand show-m" />
          <h1 tabIndex={-1}>{title}</h1>
          <p className="lead">{t('signinLead')}</p>
          {field('username', 'text', 'username')}
          {field('password', 'password', 'current-password')}
          <div className="note err-n" role="alert" hidden={!message}>
            <Icon name="alert" />
            <span id={`${id}-msg`}>{message}</span>
          </div>
          <button type="submit" className="btn primary" disabled={signIn.isPending}>{title}</button>
          <p className="login-tools">
            <button type="button" className="btn sm" lang={other} onClick={() => void setLang(other)}>
              <Icon name="globe" />
              {t('lang')}
            </button>
          </p>
        </form>
      </main>
    </div>
  );
}
