"use client";

import { create } from "zustand";
import { persist } from "zustand/middleware";
import type { UserProfile } from "@/types/api";

interface AuthState {
  token: string | null;
  expiresAtUtc: string | null;
  user: UserProfile | null;
  setAuth: (token: string, expiresAtUtc: string, user: UserProfile) => void;
  clearAuth: () => void;
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set) => ({
      token: null,
      expiresAtUtc: null,
      user: null,
      setAuth: (token, expiresAtUtc, user) =>
        set({ token, expiresAtUtc, user }),
      clearAuth: () =>
        set({
          token: null,
          expiresAtUtc: null,
          user: null,
        }),
    }),
    {
      name: "insightflow-auth",
    }
  )
);
