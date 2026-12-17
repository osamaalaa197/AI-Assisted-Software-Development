// TC-005 (T-05: the screens; the API part — old cookie replayed after sign-out → 401 — is T-04): without a session
// every protected page goes to sign-in with a same-origin return URL; sign-out ends the session (POST /auth/logout
// with the antiforgery token) and lands on sign-in. The return URL accepts only same-origin relative paths
// (ADR-007 RV-SEC-21). Antiforgery (T-04 Q1): token fetched before the first write; ANTIFORGERY_INVALID → a fresh
// token and one retry, then the 500 message.
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import { safeReturnUrl, signInPath } from '../../features/auth/lib/returnUrl';
import { apiFetch } from '../../shared/api/client';
import en from '../../shared/lib/i18n/en.json';
import { noContent, problem, PROTOTYPE_ADMIN, renderRoute } from './render';

const ORIGIN = window.location.origin;

describe('TC-005 session guard, return URL and sign-out', () => {
  beforeEach(() => localStorage.clear());

  it.each(['/', '/assets?q=1', '/categories', '/users', '/assets/7/edit', '/no-such-page'])(
    'TC005_protected_page_%s_without_a_session_goes_to_sign_in',
    async (path) => {
      const r = renderRoute(path, 'en', { me: null });
      expect(await screen.findByRole('heading', { level: 1, name: en.signin })).toBeInTheDocument();
      expect(r.where()).toBe(signInPath(path));
      expect(screen.queryByRole('banner')).toBeNull();
    },
  );

  it('TC005_after_sign_in_the_user_returns_to_the_page_asked_for', async () => {
    const r = renderRoute('/assets?q=lamp', 'en', {
      me: null,
      api: (path) => {
        if (path !== '/api/auth/login') return undefined;
        r.session.me = PROTOTYPE_ADMIN;
        return noContent();
      },
    });
    const user = userEvent.setup();
    await user.type(await screen.findByLabelText(en.username), 'khalid');
    await user.type(screen.getByLabelText(en.password), 'demo1234');
    await user.click(screen.getByRole('button', { name: en.signin }));
    expect(await screen.findByRole('heading', { level: 1, name: en.assets })).toBeInTheDocument();
    expect(r.where()).toBe('/assets?q=lamp');
  });

  it('TC005_an_outside_return_url_lands_on_the_dashboard', async () => {
    const r = renderRoute(`/login?returnUrl=${encodeURIComponent('https://evil.example/x')}`, 'en', {
      me: null,
      api: (path) => {
        if (path !== '/api/auth/login') return undefined;
        r.session.me = PROTOTYPE_ADMIN;
        return noContent();
      },
    });
    const user = userEvent.setup();
    await user.type(await screen.findByLabelText(en.username), 'khalid');
    await user.type(screen.getByLabelText(en.password), 'demo1234');
    await user.click(screen.getByRole('button', { name: en.signin }));
    expect(await screen.findByRole('heading', { level: 1, name: en.dashboard })).toBeInTheDocument();
    expect(r.where()).toBe('/');
  });

  it.each([
    ['/assets?q=1#top', '/assets?q=1#top'],
    ['/assets/7', '/assets/7'],
    ['https://evil.example/x', '/'],
    [`${ORIGIN}/assets`, '/'], // absolute URLs are refused even on the same origin: relative paths only
    ['//evil.example/x', '/'],
    ['/\\evil.example', '/'],
    ['\\\\evil.example', '/'],
    ['/a\\b', '/'],
    ['javascript:alert(1)', '/'],
    ['assets', '/'],
    [' /assets', '/'],
    ['/\tevil', '/'],
    ['/login', '/'],
    ['/login?returnUrl=%2F', '/'],
    ['', '/'],
    [null, '/'],
  ])('TC005_return_url_%s_becomes_%s', (raw, expected) => {
    expect(safeReturnUrl(raw)).toBe(expected);
  });

  it('TC005_sign_out_posts_logout_with_the_token_and_lands_on_sign_in', async () => {
    document.cookie = 'XSRF-TOKEN=token-0';
    const r = renderRoute('/assets', 'en', {
      api: (path, init) => {
        if (path !== '/api/auth/logout' || init.method !== 'POST') return undefined;
        r.session.me = null;
        return noContent();
      },
    });
    await userEvent.click(await screen.findByRole('button', { name: en.signout }));
    expect(await screen.findByRole('heading', { level: 1, name: en.signin })).toBeInTheDocument();
    expect(r.where()).toBe('/login'); // a deliberate sign-out keeps no return URL
    const logout = r.calls.find((c) => c.path === '/api/auth/logout')!;
    expect(logout.headers.get('X-XSRF-TOKEN')).toBe('token-0');

    await r.router.navigate('/assets'); // the session is gone: protected pages ask for sign-in again
    await waitFor(() => expect(r.router.state.location.pathname).toBe('/login'));
    expect(screen.queryByRole('banner')).toBeNull();
  });

  it('TC005_sign_out_with_an_expired_session_still_lands_on_sign_in', async () => {
    const r = renderRoute('/', 'en', { api: (path) => (path === '/api/auth/logout' ? problem(401, 'UNAUTHENTICATED') : undefined) });
    await userEvent.click(await screen.findByRole('button', { name: en.signout }));
    expect(await screen.findByRole('heading', { level: 1, name: en.signin })).toBeInTheDocument();
    expect(r.where()).toBe('/login');
  });

  it('TC005_sign_out_fetches_the_token_first_when_there_is_none', async () => {
    const r = renderRoute('/', 'en', { api: (path) => (path === '/api/auth/logout' ? noContent() : undefined) });
    await userEvent.click(await screen.findByRole('button', { name: en.signout }));
    await screen.findByRole('heading', { level: 1, name: en.signin });
    const paths = r.calls.map((c) => `${c.method} ${c.path}`);
    expect(paths.indexOf('GET /api/auth/antiforgery')).toBeLessThan(paths.indexOf('POST /api/auth/logout'));
    expect(r.calls.find((c) => c.path === '/api/auth/logout')!.headers.get('X-XSRF-TOKEN')).toBe('token-1');
  });

  it('TC005_stale_antiforgery_token_is_refetched_and_the_sign_out_retried_once', async () => {
    document.cookie = 'XSRF-TOKEN=stale';
    let attempts = 0;
    const r = renderRoute('/', 'en', {
      api: (path) => {
        if (path !== '/api/auth/logout') return undefined;
        attempts += 1;
        return attempts === 1 ? problem(400, 'ANTIFORGERY_INVALID') : noContent();
      },
    });
    await userEvent.click(await screen.findByRole('button', { name: en.signout }));
    expect(await screen.findByRole('heading', { level: 1, name: en.signin })).toBeInTheDocument();
    const logouts = r.calls.filter((c) => c.path === '/api/auth/logout');
    expect(logouts.map((c) => c.headers.get('X-XSRF-TOKEN'))).toEqual(['stale', 'token-1']);
  });

  it('TC005_second_antiforgery_rejection_is_not_retried_and_shows_the_500_message', async () => {
    document.cookie = 'XSRF-TOKEN=stale';
    const r = renderRoute('/', 'en', { api: (path) => (path === '/api/auth/logout' ? problem(400, 'ANTIFORGERY_INVALID') : undefined) });
    await userEvent.click(await screen.findByRole('button', { name: en.signout }));
    expect(await screen.findByRole('alert')).toHaveTextContent(en.errors.http500);
    expect(r.calls.filter((c) => c.path === '/api/auth/logout')).toHaveLength(2);
    expect(r.where()).toBe('/'); // the session may still be live: the user is not shown as signed out
  });

  it('TC005_sign_out_network_failure_keeps_the_user_and_offers_retry', async () => {
    let fail = true;
    const r = renderRoute('/', 'en', {
      api: (path) => {
        if (path !== '/api/auth/logout') return undefined;
        if (fail) throw new TypeError('Failed to fetch');
        r.session.me = null;
        return noContent();
      },
    });
    await userEvent.click(await screen.findByRole('button', { name: en.signout }));
    expect(await screen.findByRole('alert')).toHaveTextContent(en.errors.network);
    fail = false;
    await userEvent.click(screen.getByRole('button', { name: en.errors.retry }));
    expect(await screen.findByRole('heading', { level: 1, name: en.signin })).toBeInTheDocument();
  });

  it('TC005_session_ended_during_use_goes_to_sign_in_with_a_return_url', async () => {
    const r = renderRoute('/assets?q=1', 'en');
    await screen.findByRole('heading', { level: 1, name: en.assets });
    r.session.me = null; // e.g. deactivated by an admin (FR-08): every answer is now 401
    await r.queryClient
      .fetchQuery({ queryKey: ['assets'], queryFn: () => apiFetch('/api/auth/me') }) // any screen query
      .catch(() => undefined);
    await waitFor(() => expect(r.where()).toBe(signInPath('/assets?q=1')));
    expect(await screen.findByRole('heading', { level: 1, name: en.signin })).toBeInTheDocument();
  });

  it('TC005_session_check_failure_other_than_401_shows_the_error_with_retry', async () => {
    let down = true;
    renderRoute('/', 'en', { api: (path) => (path === '/api/auth/me' && down ? problem(500, 'INTERNAL_ERROR') : undefined) });
    expect(await screen.findByRole('alert', {}, { timeout: 3000 })).toHaveTextContent(en.errors.http500);
    down = false;
    await userEvent.click(screen.getByRole('button', { name: en.errors.retry }));
    expect(await screen.findByRole('heading', { level: 1, name: en.dashboard })).toBeInTheDocument();
  });
});

describe('TC-005 antiforgery in the API client (T-04 Q1)', () => {
  it('TC005_reads_never_fetch_a_token', async () => {
    const r = renderRoute('/', 'en');
    await screen.findByRole('heading', { level: 1, name: en.dashboard });
    expect(r.calls.some((c) => c.path === '/api/auth/antiforgery')).toBe(false);
  });

  it('TC005_other_400_answers_are_not_retried', async () => {
    const r = renderRoute('/', 'en', { api: (path) => (path === '/api/auth/logout' ? problem(400, 'INVALID_VALUE') : undefined) });
    await screen.findByRole('heading', { level: 1, name: en.dashboard });
    await expect(apiFetch('/api/auth/logout', { method: 'POST' })).rejects.toMatchObject({ status: 400 });
    expect(r.calls.filter((c) => c.path === '/api/auth/logout')).toHaveLength(1);
  });
});
