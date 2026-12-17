// Providers (ADR-014): TanStack Query for server data; router; i18n is initialised in main.tsx.
// API answers every screen shares (T-05): 401 on any request → the session check runs again, so the session guard
// sends the user to sign-in with this page as the return URL; 403 → the 403 page. The sign-in and sign-out writes
// (meta.ownErrors) show their own messages instead.
import { MutationCache, QueryCache, QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider, type createBrowserRouter } from 'react-router';
import { ME_KEY } from '../features/auth/api/auth';
import { ApiError } from '../shared/api/client';

type Router = ReturnType<typeof createBrowserRouter>;

export function App({ router, queryClient }: { router: Router; queryClient: QueryClient }) {
  return (
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  );
}

/** A 4xx answer is final (retrying cannot change it); a network error or 5xx is retried once. */
const retry = (failures: number, error: unknown) => failures < 1 && !(error instanceof ApiError && error.status < 500);

const isMe = (key: readonly unknown[]) => key.join('/') === ME_KEY.join('/');

export function createQueryClient(router: Pick<Router, 'navigate'>) {
  const onAuthError = (error: unknown) => {
    if (!(error instanceof ApiError)) return;
    if (error.status === 401) void queryClient.invalidateQueries({ queryKey: ME_KEY });
    if (error.status === 403) void router.navigate('/403', { replace: true });
  };
  const queryClient: QueryClient = new QueryClient({
    queryCache: new QueryCache({ onError: (error, query) => { if (!isMe(query.queryKey)) onAuthError(error); } }),
    mutationCache: new MutationCache({ onError: (error, _v, _c, mutation) => { if (!mutation.meta?.ownErrors) onAuthError(error); } }),
    defaultOptions: { queries: { retry, refetchOnWindowFocus: false } },
  });
  return queryClient;
}
