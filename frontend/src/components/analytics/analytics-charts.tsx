"use client";

import { useMemo } from "react";
import type { EChartsOption } from "echarts";
import { EChart } from "@/components/charts/echart";
import type {
  CategoryPerformance,
  MonthlyTrendPoint,
  RegionPerformance,
} from "@/types/api";

export function RevenueProfitTrendChart({
  data,
  height = 300,
}: {
  data: MonthlyTrendPoint[];
  height?: number;
}) {
  const option = useMemo<EChartsOption>(
    () => ({
      tooltip: {
        trigger: "axis",
      },
      legend: {
        top: 0,
        right: 0,
        textStyle: { fontSize: 11 },
      },
      grid: { left: 54, right: 18, top: 36, bottom: 28 },
      xAxis: {
        type: "category",
        data: data.map((d) => d.label),
      },
      yAxis: {
        type: "value",
        axisLabel: {
          formatter: (v: number) =>
            v >= 1000 ? `$${(v / 1000).toFixed(0)}k` : `$${v}`,
        },
      },
      series: [
        {
          name: "Revenue",
          type: "line",
          smooth: true,
          data: data.map((d) => d.revenue),
          itemStyle: { color: "#8b5cf6" },
          areaStyle: {
            color: {
              type: "linear",
              x: 0,
              y: 0,
              x2: 0,
              y2: 1,
              colorStops: [
                { offset: 0, color: "rgba(139, 92, 246, 0.35)" },
                { offset: 1, color: "rgba(139, 92, 246, 0.0)" },
              ],
            },
          },
        },
        {
          name: "Profit",
          type: "line",
          smooth: true,
          data: data.map((d) => d.profit),
          itemStyle: { color: "#3b82f6" },
        },
      ],
    }),
    [data]
  );

  if (data.length === 0) {
    return (
      <div
        style={{ height }}
        className="flex items-center justify-center text-xs text-muted-foreground"
      >
        No dated records in the selected range.
      </div>
    );
  }

  return <EChart option={option} height={height} />;
}

export function CategoryBreakdownChart({
  data,
  height = 300,
}: {
  data: CategoryPerformance[];
  height?: number;
}) {
  const option = useMemo<EChartsOption>(
    () => ({
      tooltip: {
        trigger: "item",
        formatter: "{b}: ${c} ({d}%)",
      },
      legend: {
        bottom: 0,
        textStyle: { fontSize: 11 },
      },
      series: [
        {
          name: "Category",
          type: "pie",
          radius: ["48%", "74%"],
          center: ["50%", "44%"],
          avoidLabelOverlap: true,
          label: { show: false },
          data: data.map((c) => ({ name: c.category, value: c.revenue })),
          color: ["#8b5cf6", "#3b82f6", "#06b6d4", "#10b981", "#6366f1", "#f59e0b"],
        },
      ],
    }),
    [data]
  );

  if (data.length === 0) {
    return (
      <div
        style={{ height }}
        className="flex items-center justify-center text-xs text-muted-foreground"
      >
        No category data available.
      </div>
    );
  }

  return <EChart option={option} height={height} />;
}

export function RegionPerformanceChart({
  data,
  height = 280,
}: {
  data: RegionPerformance[];
  height?: number;
}) {
  const option = useMemo<EChartsOption>(
    () => ({
      tooltip: {
        trigger: "axis",
        axisPointer: { type: "shadow" },
      },
      legend: {
        top: 0,
        right: 0,
        textStyle: { fontSize: 11 },
      },
      grid: { left: 54, right: 18, top: 36, bottom: 28 },
      xAxis: {
        type: "category",
        data: data.map((r) => r.region),
      },
      yAxis: {
        type: "value",
        axisLabel: {
          formatter: (v: number) =>
            v >= 1000 ? `$${(v / 1000).toFixed(0)}k` : `$${v}`,
        },
      },
      series: [
        {
          name: "Revenue",
          type: "bar",
          barMaxWidth: 28,
          data: data.map((r) => r.revenue),
          itemStyle: { color: "#8b5cf6", borderRadius: [6, 6, 0, 0] },
        },
        {
          name: "Profit",
          type: "bar",
          barMaxWidth: 28,
          data: data.map((r) => r.profit),
          itemStyle: { color: "#3b82f6", borderRadius: [6, 6, 0, 0] },
        },
      ],
    }),
    [data]
  );

  if (data.length === 0) {
    return (
      <div
        style={{ height }}
        className="flex items-center justify-center text-xs text-muted-foreground"
      >
        No regional data available.
      </div>
    );
  }

  return <EChart option={option} height={height} />;
}

export function MonthlyMarginComparisonChart({
  data,
  height = 300,
}: {
  data: MonthlyTrendPoint[];
  height?: number;
}) {
  const option = useMemo<EChartsOption>(
    () => ({
      tooltip: {
        trigger: "axis",
      },
      legend: {
        top: 0,
        right: 0,
        textStyle: { fontSize: 11 },
      },
      grid: { left: 54, right: 48, top: 36, bottom: 28 },
      xAxis: {
        type: "category",
        data: data.map((d) => d.label),
      },
      yAxis: [
        {
          type: "value",
          name: "Amount",
          axisLabel: {
            formatter: (v: number) =>
              v >= 1000 ? `$${(v / 1000).toFixed(0)}k` : `$${v}`,
          },
        },
        {
          type: "value",
          name: "Margin %",
          axisLabel: {
            formatter: "{value}%",
          },
        },
      ],
      series: [
        {
          name: "Revenue",
          type: "bar",
          barMaxWidth: 24,
          data: data.map((d) => d.revenue),
          itemStyle: { color: "#8b5cf6", borderRadius: [5, 5, 0, 0] },
        },
        {
          name: "Profit Margin %",
          type: "line",
          yAxisIndex: 1,
          smooth: true,
          data: data.map((d) => d.profitMarginPercent),
          itemStyle: { color: "#10b981" },
        },
      ],
    }),
    [data]
  );

  if (data.length === 0) {
    return (
      <div
        style={{ height }}
        className="flex items-center justify-center text-xs text-muted-foreground"
      >
        No monthly comparison data available.
      </div>
    );
  }

  return <EChart option={option} height={height} />;
}
