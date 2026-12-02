import { apiRequest } from "@/lib/api/client";
import type { Workspace } from "@/types/api";

export interface CreateWorkspacePayload {
  name: string;
  description?: string;
}

export interface UpdateWorkspacePayload {
  name: string;
  description?: string;
}

export const workspaceService = {
  getAll: () => apiRequest<Workspace[]>("/workspaces"),
  getById: (id: string) => apiRequest<Workspace>(`/workspaces/${id}`),
  create: (payload: CreateWorkspacePayload) =>
    apiRequest<Workspace>("/workspaces", { method: "POST", body: payload }),
  update: (id: string, payload: UpdateWorkspacePayload) =>
    apiRequest<Workspace>(`/workspaces/${id}`, { method: "PUT", body: payload }),
};
