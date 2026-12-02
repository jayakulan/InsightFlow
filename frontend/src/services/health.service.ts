import { apiRequest } from "@/lib/api/client";
import type { ApiHealth } from "@/types/api";

export const healthService = {
  check: () => apiRequest<ApiHealth>("/health", { token: null }),
};
