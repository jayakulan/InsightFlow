"use client";

import { useEffect, useRef } from "react";
import * as echarts from "echarts";
import type { EChartsOption } from "echarts";
import { useTheme } from "next-themes";
import { cn } from "@/lib/utils";

interface EChartProps {
  option: EChartsOption;
  className?: string;
  height?: number | string;
}

export function EChart({ option, className, height = 300 }: EChartProps) {
  const containerRef = useRef<HTMLDivElement | null>(null);
  const chartRef = useRef<echarts.ECharts | null>(null);
  const { resolvedTheme } = useTheme();

  useEffect(() => {
    const el = containerRef.current;
    if (!el) return;

    const instance = echarts.init(el);
    chartRef.current = instance;

    const observer = new ResizeObserver(() => {
      instance.resize();
    });
    observer.observe(el);

    return () => {
      observer.disconnect();
      instance.dispose();
      chartRef.current = null;
    };
  }, []);

  useEffect(() => {
    const instance = chartRef.current;
    if (!instance) return;

    const isDark = resolvedTheme === "dark";
    const textColor = isDark ? "#94a3b8" : "#64748b";
    const splitLineColor = isDark ? "rgba(148, 163, 184, 0.1)" : "rgba(15, 23, 42, 0.08)";

    const themedOption: EChartsOption = {
      backgroundColor: "transparent",
      textStyle: {
        fontFamily: "'Inter Variable', Inter, system-ui, sans-serif",
        color: textColor,
      },
      ...option,
      xAxis: Array.isArray(option.xAxis)
        ? option.xAxis
        : option.xAxis
          ? {
              axisLine: { lineStyle: { color: splitLineColor } },
              axisLabel: { color: textColor, fontSize: 11 },
              ...option.xAxis,
            }
          : undefined,
      yAxis: Array.isArray(option.yAxis)
        ? option.yAxis
        : option.yAxis
          ? {
              splitLine: { lineStyle: { color: splitLineColor } },
              axisLabel: { color: textColor, fontSize: 11 },
              ...option.yAxis,
            }
          : undefined,
    };

    instance.setOption(themedOption, true);
  }, [option, resolvedTheme]);

  return (
    <div
      ref={containerRef}
      style={{ height }}
      className={cn("w-full", className)}
    />
  );
}
