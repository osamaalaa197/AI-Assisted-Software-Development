// Sign-out (FR-01, TC-005): POST /auth/logout revokes the session on the server; then every cached answer of this
// user is dropped and the session is marked signed out (`null`), so the session guard opens sign-in without a
// return URL. A 401 means the session had already ended. Any other failure keeps the user where they are: the
// session may still be live, so they are not told otherwise.
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '../../../shared/api/client';
import { logout, ME_KEY } from '../api/auth';

export function useSignOut() {
  const queryClient = useQueryClient();
  const signedOut = () => {
    queryClient.removeQueries({ predicate: (query) => query.queryKey.join('/') !== ME_KEY.join('/') });
    queryClient.setQueryData(ME_KEY, null);
  };
  return useMutation({
    mutationFn: logout,
    meta: { ownErrors: true },
    onSuccess: signedOut,
    onError: (error) => {
      if (error instanceof ApiError && error.status === 401) signedOut();
    },
  });
}
