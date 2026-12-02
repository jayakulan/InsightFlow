import { apiRequest } from "@/lib/api/client";
import type { AuthResponse, UserProfile } from "@/types/api";

export interface RegisterPayload {
  fullName: string;
  email: string;
  password: string;
  workspaceName?: string;
  workspaceDescription?: string;
  preferredTheme?: "dark" | "light";
}

export interface LoginPayload {
  email: string;
  password: string;
}

export interface ForgotPasswordPayload {
  email: string;
}

export const authService = {
  register: (payload: RegisterPayload) =>
    apiRequest<AuthResponse>("/auth/register", {
      method: "POST",
      body: payload,
      token: null,
    }),

  login: (payload: LoginPayload) =>
    apiRequest<AuthResponse>("/auth/login", {
      method: "POST",
      body: payload,
      token: null,
    }),

  forgotPassword: (payload: ForgotPasswordPayload) =>
    apiRequest<{ message: string }>("/auth/forgot-password", {
      method: "POST",
      body: payload,
      token: null,
    }),

  logout: () =>
    apiRequest<{ message: string }>("/auth/logout", {
      method: "POST",
    }),

  me: () => apiRequest<UserProfile>("/auth/me"),
};
