"use client";

import { useMemo } from "react";
import type { EChartsOption } from "echarts";
import { EChart } from "@/components/charts/echart";
import type { AiChartConfig } from "@/types/api";

const PALETTE = ["#8b5cf6", "#3b82f6", "#06b6d4", "#10b981", "#6366f1", "#f59e0b"];

export function DynamicAiChart({ config }: { config: AiChartConfig }) {
  const option = useMemo<EChartsOption>(() => {
    const isPie = config.chartType === "pie" || config.chartType === "donut";

    if (isPie) {
      return {
        tooltip: {
          trigger: "item",
          formatter: "{b}: {c} ({d}%)",
        },
        legend: {
          bottom: 0,
          textStyle: { fontSize: 11 },
        },
        series: [
          {
            name: config.title,
            type: "pie",
            radius: config.chartType === "donut" ? ["46%", "72%"] : "70%",
            center: ["50%", "44%"],
            avoidLabelOverlap: true,
            label: { show: false },
            data: config.pieData,
            color: PALETTE,
          },
        ],
      };
    }

    const seriesType =
      config.chartType === "scatter"
        ? "scatter"
        : config.chartType === "line" || config.chartType === "area"
          ? "line"
          : "bar";

    return {
      tooltip: {
        trigger: "axis",
      },
      legend: {
        top: 0,
        right: 0,
        textStyle: { fontSize: 11 },
      },
      grid: { left: 54, right: 16, top: 36, bottom: 28 },
      xAxis: {
        type: "category",
        data: config.categories,
      },
      yAxis: {
        type: "value",
        axisLabel: {
          formatter: (v: number) =>
            Math.abs(v) >= 1000 ? `${(v / 1000).toFixed(0)}k` : `${v}`,
        },
      },
      series: config.series.map((s, idx) => ({
        name: s.name,
        type: seriesType,
        smooth: seriesType === "line",
        barMaxWidth: 28,
        data: s.data,
        itemStyle: {
          color: PALETTE[idx % PALETTE.length],
          borderRadius: seriesType === "bar" ? [5, 5, 0, 0] : undefined,
        },
        areaStyle:
          config.chartType === "area"
            ? { opacity: 0.22 }
            : undefined,
      })),
    };
  }, [config]);

  return (
    <div className="rounded-xl border border-border/80 bg-background/60 p-4">
      <div className="mb-2">
        <p className="text-xs font-semibold text-foreground">{config.title}</p>
        {config.subtitle && (
          <p className="text-[11px] text-muted-foreground">{config.subtitle}</p>
        )}
      </div>
      <EChart option={option} height={260} />
    </div>
  );
}
