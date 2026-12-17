// TC-006: a Viewer sees no Add, Categories or Users entries (header, tab bar); an admin-only page opened directly
// shows the 403 page in place (T-05 Q3) — the server still enforces every rule (TC-007, TC-076). Edit and delete
// buttons do not exist yet: T-09/T-11 add them and extend this check. Plus the API answers every screen shares:
// 401 on any query → the session check runs again (→ sign-in), 403 → the 403 page.
import { QueryClient } from '@tanstack/react-query';
import { screen, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { createQueryClient } from '../../app/App';
import { ME_KEY } from '../../features/auth/api/auth';
import { ApiError } from '../../shared/api/client';
import en from '../../shared/lib/i18n/en.json';
import { PROTOTYPE_ADMIN, renderRoute, VIEWER } from './render';

const ADMIN_ROUTES = ['/assets/new', '/assets/7/edit', '/categories', '/users'];

function navLabels(nav: HTMLElement) {
  return within(nav).getAllByRole('link').map((link) => link.textContent);
}

describe('TC-006 role-aware navigation', () => {
  it('TC006_viewer_sees_only_dashboard_and_assets_and_no_add', async () => {
    renderRoute('/', 'en', { me: VIEWER });
    await screen.findByRole('heading', { level: 1, name: en.dashboard });
    const [header, tabbar] = screen.getAllByRole('navigation', { name: en.mainNav });
    expect(navLabels(header!)).toEqual([en.dashboard, en.assets]);
    expect(navLabels(tabbar!)).toEqual([en.dashboard, en.assets]);
    expect(screen.queryByRole('link', { name: en.add })).toBeNull();
    expect(screen.queryByRole('link', { name: en.categories })).toBeNull();
    expect(screen.queryByRole('link', { name: en.users })).toBeNull();
    expect(screen.getByText(en.VIEWER)).toBeInTheDocument(); // role under the name, as the prototype
  });

  it('TC006_admin_sees_every_entry', async () => {
    renderRoute('/', 'en', { me: PROTOTYPE_ADMIN });
    await screen.findByRole('heading', { level: 1, name: en.dashboard });
    const [header, tabbar] = screen.getAllByRole('navigation', { name: en.mainNav });
    expect(navLabels(header!)).toEqual([en.dashboard, en.assets, en.categories, en.users]);
    expect(navLabels(tabbar!)).toEqual([en.dashboard, en.assets, en.add, en.categories, en.users]);
  });

  it.each(ADMIN_ROUTES)('TC006_viewer_opening_%s_sees_the_403_page_in_place', async (path) => {
    const r = renderRoute(path, 'en', { me: VIEWER });
    expect(await screen.findByText(en.forbidden)).toBeInTheDocument();
    expect(screen.getByText(en.forbiddenSub)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: en.home })).toHaveAttribute('href', '/');
    expect(screen.getByRole('banner')).toBeInTheDocument(); // inside the shell, as the prototype
    expect(r.where()).toBe(path);
    expect(document.title).toBe(`${en.forbidden} · ${en.app}`);
  });

  it.each(ADMIN_ROUTES)('TC006_admin_opening_%s_sees_the_page', async (path) => {
    renderRoute(path, 'en', { me: PROTOTYPE_ADMIN });
    expect(await screen.findByRole('heading', { level: 1 })).toBeInTheDocument();
    expect(screen.queryByText(en.forbidden)).toBeNull();
  });
});

describe('TC-006 API answers shared by every screen', () => {
  const client = () => {
    const router = { navigate: vi.fn() };
    const queryClient = createQueryClient(router);
    queryClient.setQueryData(ME_KEY, PROTOTYPE_ADMIN);
    return { router, queryClient };
  };
  const fail = (queryClient: QueryClient, status: number) =>
    queryClient.fetchQuery({ queryKey: ['assets'], queryFn: () => Promise.reject(new ApiError(status, { status })) }).catch(() => undefined);

  it('TC006_api_403_on_a_query_opens_the_403_page', async () => {
    const { router, queryClient } = client();
    await fail(queryClient, 403);
    expect(router.navigate).toHaveBeenCalledWith('/403', { replace: true });
  });

  it('TC006_api_401_on_a_query_runs_the_session_check_again', async () => {
    const { router, queryClient } = client();
    await fail(queryClient, 401);
    expect(queryClient.getQueryState(ME_KEY)?.isInvalidated).toBe(true);
    expect(router.navigate).not.toHaveBeenCalled(); // the session guard sends to sign-in with the return URL
  });

  it('TC006_api_401_or_403_on_a_write_is_handled_the_same_way', async () => {
    const { router, queryClient } = client();
    const run = (status: number) =>
      queryClient.getMutationCache().build(queryClient, { mutationFn: () => Promise.reject(new ApiError(status, null)) }).execute(undefined).catch(() => undefined);
    await run(403);
    expect(router.navigate).toHaveBeenCalledWith('/403', { replace: true });
    await run(401);
    expect(queryClient.getQueryState(ME_KEY)?.isInvalidated).toBe(true);
  });

  it('TC006_session_writes_handle_their_own_errors', async () => {
    const { router, queryClient } = client();
    await queryClient.getMutationCache()
      .build(queryClient, { mutationFn: () => Promise.reject(new ApiError(403, null)), meta: { ownErrors: true } })
      .execute(undefined).catch(() => undefined);
    expect(router.navigate).not.toHaveBeenCalled(); // e.g. sign-in refused by the Origin check: its own message
  });
});
