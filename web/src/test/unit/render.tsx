// Renders the real routes in memory, with the real i18n resources and a fake API behind `fetch`.
// The fake answers GET /api/auth/me with `me` (the prototype's Admin by default; null = no session → 401) and
// GET /api/auth/antiforgery with a token cookie; `api` answers anything else first (return undefined to fall through).
import { render } from '@testing-library/react';
import { createMemoryRouter } from 'react-router';
import { vi } from 'vitest';
import { App, createQueryClient } from '../../app/App';
import { routes } from '../../app/routes';
import type { Me } from '../../features/auth/api/auth';
import { initI18n, type Lang } from '../../shared/lib/i18n';

export const PROTOTYPE_ADMIN: Me = { id: 1, fullName: 'خالد العتيبي', username: 'khalid', role: 'ADMIN' };
export const VIEWER: Me = { id: 2, fullName: 'Sara Viewer', username: 'sara', role: 'VIEWER' };

export type FakeApi = (path: string, init: RequestInit) => Response | Promise<Response> | undefined;
export type Call = { path: string; method: string; headers: Headers; body: unknown };

export const noContent = () => new Response(null, { status: 204 });
export const json = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
export const problem = (status: number, code: string) =>
  new Response(JSON.stringify({ status, code }), { status, headers: { 'Content-Type': 'application/problem+json' } });

export function renderRoute(path: string, lang: Lang = 'ar', options: { me?: Me | null; api?: FakeApi } = {}) {
  const session = { me: options.me === undefined ? PROTOTYPE_ADMIN : options.me };
  const calls: Call[] = [];
  vi.stubGlobal('fetch', vi.fn(async (input: RequestInfo | URL, init: RequestInit = {}) => {
    const url = String(input);
    const method = (init.method ?? 'GET').toUpperCase();
    calls.push({ path: url, method, headers: new Headers(init.headers), body: typeof init.body === 'string' ? JSON.parse(init.body) : init.body });
    const answer = await options.api?.(url, init);
    if (answer) return answer;
    if (url === '/api/auth/me') return session.me ? json(200, session.me) : problem(401, 'UNAUTHENTICATED');
    if (url === '/api/auth/antiforgery') {
      document.cookie = 'XSRF-TOKEN=token-1';
      return noContent();
    }
    return problem(404, 'NOT_FOUND');
  }));
  const i18n = initI18n(lang);
  void i18n.changeLanguage(lang);
  const router = createMemoryRouter(routes, { initialEntries: [path] });
  const queryClient = createQueryClient(router);
  const where = () => router.state.location.pathname + router.state.location.search;
  return { i18n, router, queryClient, where, calls, session, ...render(<App router={router} queryClient={queryClient} />) };
}
