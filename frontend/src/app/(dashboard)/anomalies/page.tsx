"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import type { EChartsOption } from "echarts";
import {
  AlertTriangle,
  Database,
  Loader2,
  Play,
  ShieldAlert,
  UploadCloud,
} from "lucide-react";
import { datasetService } from "@/services/dataset.service";
import { intelligenceService } from "@/services/intelligence.service";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { EChart } from "@/components/charts/echart";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import type { AnomalySeverity } from "@/types/api";

const SEVERITY_META: Record<
  AnomalySeverity,
  { label: string; variant: "secondary" | "warning" | "destructive" }
> = {
  1: { label: "Low", variant: "secondary" },
  2: { label: "Medium", variant: "warning" },
  3: { label: "High", variant: "destructive" },
};

export default function AnomaliesPage() {
  const queryClient = useQueryClient();
  const { workspaces, activeWorkspaceId } = useWorkspaceStore();
  const workspaceId = activeWorkspaceId ?? workspaces[0]?.id ?? "";

  const [selectedDatasetId, setSelectedDatasetId] = useState("");
  const [metric, setMetric] = useState("Revenue");
  const [method, setMethod] = useState("auto");
  const [engineUsed, setEngineUsed] = useState<string | null>(null);

  const { data: datasets, isLoading: datasetsLoading } = useQuery({
    queryKey: ["datasets", workspaceId],
    queryFn: () => datasetService.getAll(workspaceId),
    enabled: Boolean(workspaceId),
  });

  const importedDatasets = (datasets ?? []).filter((d) => d.status === 3);
  const activeDatasetId =
    selectedDatasetId && importedDatasets.some((d) => d.id === selectedDatasetId)
      ? selectedDatasetId
      : importedDatasets[0]?.id ?? "";

  const { data: anomalies, isLoading: anomaliesLoading } = useQuery({
    queryKey: ["anomalies", workspaceId, activeDatasetId],
    queryFn: () => intelligenceService.getAnomalies(workspaceId, activeDatasetId),
    enabled: Boolean(workspaceId && activeDatasetId),
  });

  const analyzeMutation = useMutation({
    mutationFn: () =>
      intelligenceService.analyzeAnomalies({
        workspaceId,
        datasetId: activeDatasetId,
        metric,
        method,
      }),
    onSuccess: (res) => {
      setEngineUsed(res.engineUsed);
      queryClient.invalidateQueries({
        queryKey: ["anomalies", workspaceId, activeDatasetId],
      });
      queryClient.invalidateQueries({ queryKey: ["notifications", workspaceId] });
    },
  });

  const chartOption = useMemo<EChartsOption>(() => {
    const list = anomalies ?? [];
    return {
      tooltip: { trigger: "axis" },
      legend: { top: 0, right: 0, textStyle: { fontSize: 11 } },
      grid: { left: 54, right: 18, top: 36, bottom: 28 },
      xAxis: {
        type: "category",
        data: list.map((a) => a.period),
      },
      yAxis: {
        type: "value",
        axisLabel: {
          formatter: (v: number) =>
            Math.abs(v) >= 1000 ? `$${(v / 1000).toFixed(0)}k` : `${v}`,
        },
      },
      series: [
        {
          name: "Actual Value",
          type: "bar",
          barMaxWidth: 26,
          data: list.map((a) => a.actualValue),
          itemStyle: { color: "#f43f5e", borderRadius: [5, 5, 0, 0] },
        },
        {
          name: "Expected Baseline",
          type: "line",
          smooth: true,
          data: list.map((a) => a.expectedValue),
          itemStyle: { color: "#3b82f6" },
        },
      ],
    };
  }, [anomalies]);

  if (datasetsLoading) {
    return <Skeleton className="h-80 w-full rounded-xl" />;
  }

  if (importedDatasets.length === 0) {
    return (
      <Card className="mx-auto max-w-2xl border-dashed">
        <CardContent className="flex flex-col items-center px-6 py-14 text-center">
          <AlertTriangle className="h-10 w-10 text-amber-500" />
          <h2 className="mt-4 font-display text-lg font-semibold">
            Import a Dataset for Anomaly Detection
          </h2>
          <p className="mt-2 max-w-md text-xs text-muted-foreground">
            Upload and confirm a dataset first to detect statistical and ML outliers
            across revenue, profit, orders, and regional performance.
          </p>
          <Link href="/datasets" className="mt-6">
            <Button>
              <UploadCloud className="h-4 w-4" />
              Open Datasets
            </Button>
          </Link>
        </CardContent>
      </Card>
    );
  }

  const list = anomalies ?? [];
  const highCount = list.filter((a) => a.severity === 3).length;

  return (
    <div className="space-y-6">
      {/* Control Bar */}
      <Card>
        <CardContent className="flex flex-col gap-3 p-4 lg:flex-row lg:items-center lg:justify-between">
          <div className="flex flex-wrap items-center gap-3">
            <div className="flex items-center gap-2 rounded-lg border border-border bg-background/60 px-3 py-1.5 text-xs">
              <Database className="h-3.5 w-3.5 text-primary" />
              <select
                value={activeDatasetId}
                onChange={(e) => setSelectedDatasetId(e.target.value)}
                aria-label="Dataset"
                className="bg-transparent font-medium text-foreground focus:outline-none"
              >
                {importedDatasets.map((ds) => (
                  <option
                    key={ds.id}
                    value={ds.id}
                    className="bg-popover text-popover-foreground"
                  >
                    {ds.name} ({ds.rowCount} rows)
                  </option>
                ))}
              </select>
            </div>

            <select
              value={metric}
              onChange={(e) => setMetric(e.target.value)}
              aria-label="Metric"
              className="h-8 rounded-lg border border-border bg-background/60 px-2.5 text-xs text-foreground"
            >
              <option value="Revenue">Metric: Revenue</option>
              <option value="Profit">Metric: Profit</option>
              <option value="Orders">Metric: Orders</option>
            </select>

            <select
              value={method}
              onChange={(e) => setMethod(e.target.value)}
              aria-label="Detection Method"
              className="h-8 rounded-lg border border-border bg-background/60 px-2.5 text-xs text-foreground"
            >
              <option value="auto">Engine: Auto (ML + Statistical)</option>
              <option value="statistical">Engine: Statistical (Z-Score / IQR)</option>
              <option value="ml">Engine: Python FastAPI ML</option>
            </select>
          </div>

          <Button
            type="button"
            onClick={() => analyzeMutation.mutate()}
            disabled={analyzeMutation.isPending}
          >
            {analyzeMutation.isPending ? (
              <>
                <Loader2 className="h-4 w-4 animate-spin" />
                Analyzing...
              </>
            ) : (
              <>
                <Play className="h-4 w-4" />
                Run Anomaly Detection
              </>
            )}
          </Button>
        </CardContent>
      </Card>

      {/* Summary Cards */}
      <div className="grid gap-4 sm:grid-cols-3">
        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">Detected Anomalies</p>
            <p className="mt-1 font-display text-2xl font-semibold tabular-nums">
              {list.length}
            </p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">High Severity</p>
            <p className="mt-1 font-display text-2xl font-semibold text-rose-500 tabular-nums">
              {highCount}
            </p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">Active Detection Engine</p>
            <p className="mt-1 truncate text-sm font-semibold text-foreground">
              {engineUsed ?? "Z-Score / IQR / Isolation Forest"}
            </p>
          </CardContent>
        </Card>
      </div>

      {/* Actual vs Expected Baseline Chart */}
      {list.length > 0 && (
        <Card>
          <CardHeader>
            <CardTitle>Anomaly Actual vs. Expected Baseline</CardTitle>
            <CardDescription>
              Statistical outliers compared against rolling / median expectations
            </CardDescription>
          </CardHeader>
          <CardContent>
            <EChart option={chartOption} height={280} />
          </CardContent>
        </Card>
      )}

      {/* Anomaly Events Table */}
      <Card>
        <CardHeader>
          <CardTitle>Detected Anomaly Events</CardTitle>
          <CardDescription>
            Statistical outliers reflect unusual variance (campaigns, seasonality, or
            regional shifts) and are not automatically classified as fraud.
          </CardDescription>
        </CardHeader>
        <CardContent>
          {anomaliesLoading ? (
            <Skeleton className="h-48 w-full" />
          ) : list.length === 0 ? (
            <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-border py-12 text-center">
              <ShieldAlert className="h-8 w-8 text-muted-foreground/50" />
              <p className="mt-3 text-sm font-medium text-foreground">
                No anomalies recorded for this dataset yet
              </p>
              <p className="mt-1 text-xs text-muted-foreground">
                Click &ldquo;Run Anomaly Detection&rdquo; above to scan Z-score, IQR,
                rolling average, and ML baselines.
              </p>
            </div>
          ) : (
            <div className="space-y-3">
              {list.map((a) => {
                const meta = SEVERITY_META[a.severity] ?? SEVERITY_META[2];
                return (
                  <div
                    key={a.id}
                    className="rounded-xl border border-border bg-background/50 p-4"
                  >
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <div className="flex flex-wrap items-center gap-2">
                        <Badge variant={meta.variant}>{meta.label}</Badge>
                        <span className="text-sm font-semibold text-foreground">
                          {a.anomalyType}
                        </span>
                        <span className="rounded bg-secondary px-2 py-0.5 text-[11px] text-muted-foreground">
                          {a.period}
                        </span>
                      </div>
                      <span className="font-mono text-[11px] text-muted-foreground">
                        {a.detector}
                      </span>
                    </div>

                    <div className="mt-2.5 flex flex-wrap gap-5 text-xs tabular-nums">
                      <span>
                        Metric: <strong className="text-foreground">{a.metric}</strong>
                      </span>
                      <span>
                        Actual:{" "}
                        <strong className="text-foreground">
                          {a.actualValue.toLocaleString()}
                        </strong>
                      </span>
                      <span>
                        Expected:{" "}
                        <strong className="text-foreground">
                          {a.expectedValue.toLocaleString()}
                        </strong>
                      </span>
                      <span>
                        Deviation:{" "}
                        <strong
                          className={
                            a.deviationPercent >= 0
                              ? "text-emerald-500"
                              : "text-rose-500"
                          }
                        >
                          {a.deviationPercent >= 0 ? "+" : ""}
                          {a.deviationPercent.toFixed(1)}%
                        </strong>
                      </span>
                    </div>

                    <p className="mt-2 text-xs leading-relaxed text-muted-foreground">
                      {a.explanation}
                    </p>
                  </div>
                );
              })}
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
