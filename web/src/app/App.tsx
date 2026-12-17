// Providers (ADR-014): TanStack Query for server data; router; i18n is initialised in main.tsx.
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider, type createBrowserRouter } from 'react-router';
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

export function createQueryClient() {
  return new QueryClient({ defaultOptions: { queries: { retry, refetchOnWindowFocus: false } } });
}
