/**
 * authStore.ts
 * Zustand store for JWT authentication state.
 * Token is persisted to localStorage so users stay logged in across page refreshes.
 */

import { create } from 'zustand';
import { persist } from 'zustand/middleware';

export interface AuthUser {
  username: string;
  displayName: string | null;
  token: string;
  expiresAt: string; // ISO string
}

interface AuthState {
  user: AuthUser | null;
  isAuthenticated: boolean;
  setUser: (user: AuthUser) => void;
  clearUser: () => void;
  isTokenExpired: () => boolean;
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set, get) => ({
      user: null,
      isAuthenticated: false,

      setUser: (user: AuthUser) =>
        set({ user, isAuthenticated: true }),

      clearUser: () =>
        set({ user: null, isAuthenticated: false }),

      isTokenExpired: () => {
        const user = get().user;
        if (!user) return true;
        return new Date(user.expiresAt) <= new Date();
      },
    }),
    {
      name: 'jarvis-auth',
      partialize: (state) => ({ user: state.user, isAuthenticated: state.isAuthenticated }),
    }
  )
);
