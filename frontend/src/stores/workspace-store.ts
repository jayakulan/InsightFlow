"use client";

import { create } from "zustand";
import { persist } from "zustand/middleware";
import type { Workspace } from "@/types/api";

interface WorkspaceState {
  workspaces: Workspace[];
  activeWorkspaceId: string | null;
  setWorkspaces: (workspaces: Workspace[]) => void;
  setActiveWorkspaceId: (id: string) => void;
  reset: () => void;
}

export const useWorkspaceStore = create<WorkspaceState>()(
  persist(
    (set) => ({
      workspaces: [],
      activeWorkspaceId: null,
      setWorkspaces: (workspaces) =>
        set((state) => ({
          workspaces,
          activeWorkspaceId:
            workspaces.find((w) => w.id === state.activeWorkspaceId)?.id ??
            workspaces[0]?.id ??
            null,
        })),
      setActiveWorkspaceId: (activeWorkspaceId) => set({ activeWorkspaceId }),
      reset: () =>
        set({
          workspaces: [],
          activeWorkspaceId: null,
        }),
    }),
    {
      name: "insightflow-workspace",
    }
  )
);
