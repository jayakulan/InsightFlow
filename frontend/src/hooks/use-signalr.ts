"use client";

import { useEffect } from "react";
import * as signalR from "@microsoft/signalr";
import { useQueryClient } from "@tanstack/react-query";
import { useAuthStore } from "@/stores/auth-store";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { useRealtimeStore } from "@/stores/realtime-store";
import type { JobProgressEvent, NotificationItem } from "@/types/api";

const HUB_BASE = (
  process.env.NEXT_PUBLIC_API_URL?.replace(/\/api\/?$/, "") ||
  "http://localhost:5000"
);

export function useSignalR() {
  const token = useAuthStore((s) => s.token);
  const activeWorkspaceId = useWorkspaceStore((s) => s.activeWorkspaceId);
  const queryClient = useQueryClient();
  const { setConnected, upsertProgress } = useRealtimeStore();

  useEffect(() => {
    if (!token || !activeWorkspaceId) {
      setConnected(false);
      return;
    }

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(`${HUB_BASE}/hubs/notifications`, {
        accessTokenFactory: () => token,
      })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    connection.on("JobProgress", (event: JobProgressEvent) => {
      upsertProgress(event);
      if (event.status === "Completed" || event.status === "Failed") {
        if (event.jobType === "report") {
          queryClient.invalidateQueries({ queryKey: ["reports", event.workspaceId] });
        } else if (event.jobType === "anomaly") {
          queryClient.invalidateQueries({ queryKey: ["anomalies", event.workspaceId] });
        } else if (event.jobType === "forecast") {
          queryClient.invalidateQueries({ queryKey: ["forecasts", event.workspaceId] });
        }
      }
    });

    connection.on("NotificationReceived", (notification: NotificationItem) => {
      queryClient.invalidateQueries({
        queryKey: ["notifications", notification.workspaceId],
      });
    });

    connection.onreconnected(() => {
      setConnected(true);
      connection.invoke("JoinWorkspace", activeWorkspaceId).catch(() => {});
    });

    connection.onclose(() => {
      setConnected(false);
    });

    let active = true;
    connection
      .start()
      .then(async () => {
        if (!active) return;
        setConnected(true);
        await connection.invoke("JoinWorkspace", activeWorkspaceId);
      })
      .catch(() => {
        if (active) setConnected(false);
      });

    return () => {
      active = false;
      setConnected(false);
      connection.stop().catch(() => {});
    };
  }, [token, activeWorkspaceId, queryClient, setConnected, upsertProgress]);
}
