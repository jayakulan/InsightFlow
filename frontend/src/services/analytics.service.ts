import { apiRequest } from "@/lib/api/client";
import type {
  AnalyticsOverview,
  CategoryPerformance,
  MonthlyTrendPoint,
  PeriodCompareRequest,
  PeriodCompareResult,
  ProductPerformance,
  RegionPerformance,
} from "@/types/api";

export interface AnalyticsFilterParams {
  workspaceId: string;
  datasetId?: string;
  startDate?: string;
  endDate?: string;
  top?: number;
}

function buildQuery(params: AnalyticsFilterParams): string {
  const sp = new URLSearchParams();
  sp.set("workspaceId", params.workspaceId);
  if (params.datasetId) sp.set("datasetId", params.datasetId);
  if (params.startDate) sp.set("startDate", params.startDate);
  if (params.endDate) sp.set("endDate", params.endDate);
  if (params.top !== undefined) sp.set("top", String(params.top));
  return sp.toString();
}

export const analyticsService = {
  getOverview: (params: AnalyticsFilterParams) =>
    apiRequest<AnalyticsOverview>(`/analytics/overview?${buildQuery(params)}`),

  getMonthlyTrends: (params: AnalyticsFilterParams) =>
    apiRequest<MonthlyTrendPoint[]>(`/analytics/revenue?${buildQuery(params)}`),

  getTopProducts: (params: AnalyticsFilterParams) =>
    apiRequest<ProductPerformance[]>(`/analytics/products?${buildQuery(params)}`),

  getRegions: (params: AnalyticsFilterParams) =>
    apiRequest<RegionPerformance[]>(`/analytics/regions?${buildQuery(params)}`),

  getCategories: (params: AnalyticsFilterParams) =>
    apiRequest<CategoryPerformance[]>(`/analytics/categories?${buildQuery(params)}`),

  comparePeriods: (payload: PeriodCompareRequest) =>
    apiRequest<PeriodCompareResult>("/analytics/compare", {
      method: "POST",
      body: payload,
    }),
};
