// The session (TanStack Query over GET /auth/me): the guard, the header and the sign-in page read it.
import { useQuery } from '@tanstack/react-query';
import { ApiError } from '../../../shared/api/client';
import { fetchMe, ME_KEY, type Me } from '../api/auth';

export function useMe() {
  return useQuery<Me | null>({ queryKey: ME_KEY, queryFn: fetchMe });
}

/** No valid session: 401 from the API, or signed out on purpose (`null` in the cache). */
export function isSignedOut(me: { data: Me | null | undefined; error: unknown }): boolean {
  return me.data === null || (me.error instanceof ApiError && me.error.status === 401);
}
