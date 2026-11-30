import { createContext, useCallback, useContext, useMemo } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import * as authApi from '../api/auth.js';
import * as setupApi from '../api/setup.js';

export const ME_QUERY_KEY = ['me'];
export const SETUP_STATUS_QUERY_KEY = ['setup-status'];

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const queryClient = useQueryClient();
  const meQuery = useQuery({
    queryKey: ME_QUERY_KEY,
    queryFn: async ({ signal }) => {
      try {
        return await authApi.getMe(signal);
      } catch (error) {
        if (error?.status === 401) return null;
        throw error;
      }
    },
    staleTime: 60_000,
    retry: false,
  });

  const setupQuery = useQuery({
    queryKey: SETUP_STATUS_QUERY_KEY,
    queryFn: ({ signal }) => setupApi.getSetupStatus(signal),
    enabled: meQuery.isSuccess && meQuery.data === null,
    staleTime: 60_000,
    retry: false,
  });

  const markAccountCreated = useCallback(
    (user) => {
      queryClient.setQueryData(SETUP_STATUS_QUERY_KEY, { accountExists: true });
      queryClient.setQueryData(ME_QUERY_KEY, user);
    },
    [queryClient],
  );

  const login = useCallback(
    async (email, password) => {
      const user = await authApi.login(email, password);
      queryClient.setQueryData(ME_QUERY_KEY, user);
      return user;
    },
    [queryClient],
  );

  const createAccount = useCallback(
    async (form) => {
      try {
        const user = await setupApi.createAccount(form);
        markAccountCreated(user);
        return user;
      } catch (error) {
        if (error?.code === 'account_already_exists') {
          queryClient.setQueryData(SETUP_STATUS_QUERY_KEY, { accountExists: true });
        }
        throw error;
      }
    },
    [queryClient, markAccountCreated],
  );

  const logout = useCallback(async () => {
    try {
      await authApi.logout();
    } finally {
      queryClient.clear();
      queryClient.setQueryData(ME_QUERY_KEY, null);
      queryClient.setQueryData(SETUP_STATUS_QUERY_KEY, { accountExists: true });
    }
  }, [queryClient]);

  const refresh = useCallback(
    () => queryClient.invalidateQueries({ queryKey: ME_QUERY_KEY }),
    [queryClient],
  );

  const user = meQuery.data ?? null;
  const accountExists = user ? true : (setupQuery.data?.accountExists ?? null);
  const isLoading = meQuery.isPending || (meQuery.data === null && setupQuery.isPending);

  const value = useMemo(
    () => ({
      user,
      accountExists,
      isLoading,
      error: meQuery.error ?? setupQuery.error,
      login,
      createAccount,
      logout,
      refresh,
    }),
    [
      user,
      accountExists,
      isLoading,
      meQuery.error,
      setupQuery.error,
      login,
      createAccount,
      logout,
      refresh,
    ],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>');
  return context;
}
