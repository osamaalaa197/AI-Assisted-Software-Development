// TC-001 (T-05: the sign-in screen; the API part is T-04): SCR-01 converted from the prototype; an active user
// signs in — the username may be typed in another letter case, the server compares it — and lands on the
// dashboard. INVALID_CREDENTIALS and 429 show the approved ui-spec §6 texts; blank fields are stopped in the page.
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import ar from '../../shared/lib/i18n/ar.json';
import en from '../../shared/lib/i18n/en.json';
import { noContent, problem, PROTOTYPE_ADMIN, renderRoute } from './render';

async function signIn(username: string, password: string, lang: 'ar' | 'en' = 'en') {
  const s = lang === 'en' ? en : ar;
  const user = userEvent.setup();
  await user.type(await screen.findByLabelText(s.username), username);
  await user.type(screen.getByLabelText(s.password), password);
  await user.click(screen.getByRole('button', { name: s.signin }));
}

describe('TC-001 sign-in screen', () => {
  beforeEach(() => localStorage.clear());

  it('TC001_sign_in_screen_is_converted_from_the_prototype', async () => {
    renderRoute('/login', 'ar', { me: null });
    expect(await screen.findByRole('heading', { level: 1, name: ar.signin })).toBeInTheDocument();
    expect(screen.getByText(ar.signinLead)).toBeInTheDocument();
    expect(screen.getByText(ar.sideTitle)).toBeInTheDocument();
    expect(screen.getByLabelText(ar.username)).toHaveAttribute('autocomplete', 'username');
    expect(screen.getByLabelText(ar.password)).toHaveAttribute('type', 'password');
    expect(screen.getByRole('button', { name: ar.lang })).toBeInTheDocument();
    expect(screen.queryByRole('banner')).toBeNull(); // outside the app shell, as the prototype
    expect(document.title).toBe(`${ar.signin} · ${ar.app}`);
  });

  it('TC001_username_in_another_letter_case_signs_in_and_lands_on_the_dashboard', async () => {
    const r = renderRoute('/login', 'en', {
      me: null,
      api: (path, init) => {
        if (path !== '/api/auth/login') return undefined;
        r.session.me = PROTOTYPE_ADMIN; // the server compares case-insensitively (citext, T-04)
        return init.method === 'POST' ? noContent() : undefined;
      },
    });
    await signIn('KHALID', 'demo1234');
    expect(await screen.findByRole('heading', { level: 1, name: en.dashboard })).toBeInTheDocument();
    expect(r.where()).toBe('/');
    const login = r.calls.find((c) => c.path === '/api/auth/login')!;
    expect(login.method).toBe('POST');
    expect(login.body).toEqual({ username: 'KHALID', password: 'demo1234' }); // sent as typed
    expect(login.headers.get('Content-Type')).toBe('application/json');
  });

  it.each([['en', en], ['ar', ar]] as const)('TC001_invalid_credentials_show_the_approved_message_%s', async (lang, s) => {
    renderRoute('/login', lang, { me: null, api: (path) => (path === '/api/auth/login' ? problem(400, 'INVALID_CREDENTIALS') : undefined) });
    await signIn('nobody', 'wrong-password', lang);
    expect(await screen.findByRole('alert')).toHaveTextContent(s.errors.INVALID_CREDENTIALS);
    expect(screen.getByRole('heading', { level: 1, name: s.signin })).toBeInTheDocument();
  });

  it('TC001_too_many_attempts_shows_the_429_message', async () => {
    renderRoute('/login', 'en', { me: null, api: (path) => (path === '/api/auth/login' ? problem(429, 'TOO_MANY_ATTEMPTS') : undefined) });
    await signIn('khalid', 'wrong-password');
    expect(await screen.findByRole('alert')).toHaveTextContent(en.errors.http429);
  });

  it('TC001_network_failure_shows_the_network_message', async () => {
    renderRoute('/login', 'en', {
      me: null,
      api: (path) => {
        if (path === '/api/auth/login') throw new TypeError('Failed to fetch');
        return undefined;
      },
    });
    await signIn('khalid', 'demo1234');
    expect(await screen.findByRole('alert')).toHaveTextContent(en.errors.network);
  });

  it('TC001_blank_field_is_marked_required_and_focused_without_calling_the_api', async () => {
    const r = renderRoute('/login', 'en', { me: null });
    const user = userEvent.setup();
    await user.type(await screen.findByLabelText(en.username), 'khalid');
    await user.click(screen.getByRole('button', { name: en.signin }));
    const password = screen.getByLabelText(en.password);
    expect(screen.getByRole('alert')).toHaveTextContent(en.required);
    expect(password).toHaveAttribute('aria-invalid', 'true');
    expect(password).toHaveAccessibleDescription(en.required);
    expect(password).toHaveFocus();
    expect(r.calls.some((c) => c.path === '/api/auth/login')).toBe(false);
  });

  it('TC001_signed_in_user_opening_sign_in_goes_to_the_dashboard', async () => {
    const r = renderRoute('/login', 'en');
    expect(await screen.findByRole('heading', { level: 1, name: en.dashboard })).toBeInTheDocument();
    await waitFor(() => expect(r.where()).toBe('/'));
  });
});
