import { apiRequest } from "@/lib/api/client";
import type {
  AnalyzeAnomaliesResult,
  AnomalyEvent,
  ForecastRun,
  NotificationItem,
  ReportJob,
} from "@/types/api";

const API_BASE_URL =
  process.env.NEXT_PUBLIC_API_URL?.replace(/\/$/, "") || "http://localhost:5000/api";

function getStoredToken(): string | null {
  if (typeof window === "undefined") return null;
  try {
    const raw = localStorage.getItem("insightflow-auth");
    if (!raw) return null;
    const parsed = JSON.parse(raw) as { state?: { token?: string | null } };
    return parsed?.state?.token ?? null;
  } catch {
    return null;
  }
}

export const intelligenceService = {
  // Anomalies
  getAnomalies: (workspaceId: string, datasetId?: string) => {
    const qs = new URLSearchParams({ workspaceId });
    if (datasetId) qs.set("datasetId", datasetId);
    return apiRequest<AnomalyEvent[]>(`/anomalies?${qs.toString()}`);
  },

  analyzeAnomalies: (payload: {
    workspaceId: string;
    datasetId: string;
    metric?: string;
    method?: string;
  }) =>
    apiRequest<AnalyzeAnomaliesResult>("/anomalies/analyze", {
      method: "POST",
      body: payload,
    }),

  // Forecasting
  getForecastRuns: (workspaceId: string, datasetId?: string) => {
    const qs = new URLSearchParams({ workspaceId });
    if (datasetId) qs.set("datasetId", datasetId);
    return apiRequest<ForecastRun[]>(`/forecasting?${qs.toString()}`);
  },

  predictForecast: (payload: {
    workspaceId: string;
    datasetId: string;
    metric?: string;
    horizonMonths?: number;
    modelType?: string;
  }) =>
    apiRequest<ForecastRun>("/forecasting/predict", {
      method: "POST",
      body: payload,
    }),

  // Reports
  getReports: (workspaceId: string) =>
    apiRequest<ReportJob[]>(`/reports?workspaceId=${encodeURIComponent(workspaceId)}`),

  generateReport: (payload: {
    workspaceId: string;
    datasetId: string;
    title?: string;
  }) =>
    apiRequest<ReportJob>("/reports/generate", {
      method: "POST",
      body: payload,
    }),

  downloadReport: async (
    reportId: string,
    workspaceId: string,
    format: "pdf" | "xlsx",
    fallbackName: string
  ) => {
    const token = getStoredToken();
    const res = await fetch(
      `${API_BASE_URL}/reports/${reportId}/download?workspaceId=${encodeURIComponent(workspaceId)}&format=${format}`,
      {
        headers: token ? { Authorization: `Bearer ${token}` } : undefined,
      }
    );

    if (!res.ok) {
      throw new Error(`Failed to download ${format.toUpperCase()} report (${res.status}).`);
    }

    const blob = await res.blob();
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `${fallbackName}.${format}`;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
  },

  // Notifications
  getNotifications: (workspaceId: string) =>
    apiRequest<NotificationItem[]>(
      `/notifications?workspaceId=${encodeURIComponent(workspaceId)}`
    ),

  markNotificationRead: (id: string) =>
    apiRequest<void>(`/notifications/${id}/read`, { method: "POST" }),

  markAllNotificationsRead: (workspaceId: string) =>
    apiRequest<void>(
      `/notifications/read-all?workspaceId=${encodeURIComponent(workspaceId)}`,
      { method: "POST" }
    ),
};
