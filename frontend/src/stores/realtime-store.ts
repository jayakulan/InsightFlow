"use client";

import { create } from "zustand";
import type { JobProgressEvent } from "@/types/api";

interface RealtimeState {
  connected: boolean;
  progressByJobId: Record<string, JobProgressEvent>;
  latestProgress: JobProgressEvent | null;
  setConnected: (connected: boolean) => void;
  upsertProgress: (event: JobProgressEvent) => void;
}

export const useRealtimeStore = create<RealtimeState>((set) => ({
  connected: false,
  progressByJobId: {},
  latestProgress: null,
  setConnected: (connected) => set({ connected }),
  upsertProgress: (event) =>
    set((state) => ({
      latestProgress: event,
      progressByJobId: {
        ...state.progressByJobId,
        [event.jobId]: event,
      },
    })),
}));
