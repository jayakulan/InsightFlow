"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import type { EChartsOption } from "echarts";
import {
  AlertCircle,
  Database,
  Info,
  Loader2,
  Play,
  TrendingUp,
  UploadCloud,
} from "lucide-react";
import { datasetService } from "@/services/dataset.service";
import { intelligenceService } from "@/services/intelligence.service";
import { ApiError } from "@/lib/api/client";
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

export default function ForecastingPage() {
  const queryClient = useQueryClient();
  const { workspaces, activeWorkspaceId } = useWorkspaceStore();
  const workspaceId = activeWorkspaceId ?? workspaces[0]?.id ?? "";

  const [selectedDatasetId, setSelectedDatasetId] = useState("");
  const [metric, setMetric] = useState("Revenue");
  const [horizonMonths, setHorizonMonths] = useState(3);
  const [modelType, setModelType] = useState("auto");
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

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

  const { data: runs, isLoading: runsLoading } = useQuery({
    queryKey: ["forecasts", workspaceId, activeDatasetId],
    queryFn: () => intelligenceService.getForecastRuns(workspaceId, activeDatasetId),
    enabled: Boolean(workspaceId && activeDatasetId),
  });

  const predictMutation = useMutation({
    mutationFn: () =>
      intelligenceService.predictForecast({
        workspaceId,
        datasetId: activeDatasetId,
        metric,
        horizonMonths,
        modelType,
      }),
    onMutate: () => setErrorMsg(null),
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["forecasts", workspaceId, activeDatasetId],
      });
      queryClient.invalidateQueries({ queryKey: ["notifications", workspaceId] });
    },
    onError: (err) => {
      setErrorMsg(
        err instanceof ApiError ? err.message : "Failed to generate forecast."
      );
    },
  });

  const latestRun = runs?.[0];

  const chartOption = useMemo<EChartsOption>(() => {
    if (!latestRun) return {};

    const histLabels = latestRun.historical.map((h) => h.label);
    const predLabels = latestRun.predictions.map((p) => p.label);
    const allLabels = [...histLabels, ...predLabels];

    const histSeries: (number | null)[] = [
      ...latestRun.historical.map((h) => h.actualValue),
      ...predLabels.map(() => null),
    ];

    const lastHist = latestRun.historical[latestRun.historical.length - 1];
    const predSeries: (number | null)[] = [
      ...histLabels.slice(0, -1).map(() => null),
      lastHist ? lastHist.actualValue : null,
      ...latestRun.predictions.map((p) => p.predictedValue),
    ];

    const lowerSeries: (number | null)[] = [
      ...histLabels.map(() => null),
      ...latestRun.predictions.map((p) => p.lowerBound),
    ];

    const upperSeries: (number | null)[] = [
      ...histLabels.map(() => null),
      ...latestRun.predictions.map((p) => p.upperBound),
    ];

    return {
      tooltip: { trigger: "axis" },
      legend: { top: 0, right: 0, textStyle: { fontSize: 11 } },
      grid: { left: 56, right: 20, top: 38, bottom: 28 },
      xAxis: { type: "category", data: allLabels },
      yAxis: {
        type: "value",
        axisLabel: {
          formatter: (v: number) =>
            v >= 1000 ? `$${(v / 1000).toFixed(0)}k` : `${v}`,
        },
      },
      series: [
        {
          name: "Historical",
          type: "line",
          smooth: true,
          data: histSeries,
          itemStyle: { color: "#8b5cf6" },
        },
        {
          name: "Predicted",
          type: "line",
          smooth: true,
          lineStyle: { type: "dashed", width: 2.5 },
          data: predSeries,
          itemStyle: { color: "#06b6d4" },
        },
        {
          name: "Upper Bound (95%)",
          type: "line",
          smooth: true,
          lineStyle: { width: 1, opacity: 0.45 },
          data: upperSeries,
          itemStyle: { color: "#10b981" },
        },
        {
          name: "Lower Bound (95%)",
          type: "line",
          smooth: true,
          lineStyle: { width: 1, opacity: 0.45 },
          data: lowerSeries,
          itemStyle: { color: "#f59e0b" },
        },
      ],
    };
  }, [latestRun]);

  if (datasetsLoading) {
    return <Skeleton className="h-80 w-full rounded-xl" />;
  }

  if (importedDatasets.length === 0) {
    return (
      <Card className="mx-auto max-w-2xl border-dashed">
        <CardContent className="flex flex-col items-center px-6 py-14 text-center">
          <TrendingUp className="h-10 w-10 text-primary" />
          <h2 className="mt-4 font-display text-lg font-semibold">
            Import a Dataset for Sales Forecasting
          </h2>
          <p className="mt-2 max-w-md text-xs text-muted-foreground">
            Upload and confirm a dataset with chronological dates to train and
            evaluate forecasting models.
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

  return (
    <div className="space-y-6">
      {/* Controls */}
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
                    {ds.name}
                  </option>
                ))}
              </select>
            </div>

            <select
              value={metric}
              onChange={(e) => setMetric(e.target.value)}
              aria-label="Metric"
              className="h-8 rounded-lg border border-border bg-background/60 px-2.5 text-xs"
            >
              <option value="Revenue">Metric: Revenue</option>
              <option value="Profit">Metric: Profit</option>
              <option value="Orders">Metric: Orders</option>
            </select>

            <select
              value={horizonMonths}
              onChange={(e) => setHorizonMonths(Number(e.target.value))}
              aria-label="Forecast Horizon"
              className="h-8 rounded-lg border border-border bg-background/60 px-2.5 text-xs"
            >
              <option value={3}>Horizon: 3 Months</option>
              <option value={6}>Horizon: 6 Months</option>
              <option value={12}>Horizon: 12 Months</option>
            </select>

            <select
              value={modelType}
              onChange={(e) => setModelType(e.target.value)}
              aria-label="Model Type"
              className="h-8 rounded-lg border border-border bg-background/60 px-2.5 text-xs"
            >
              <option value="auto">Model: Auto (Best RMSE)</option>
              <option value="linear_regression">Model: Linear Regression</option>
              <option value="random_forest">Model: Random Forest</option>
            </select>
          </div>

          <Button
            type="button"
            onClick={() => predictMutation.mutate()}
            disabled={predictMutation.isPending}
          >
            {predictMutation.isPending ? (
              <>
                <Loader2 className="h-4 w-4 animate-spin" />
                Forecasting...
              </>
            ) : (
              <>
                <Play className="h-4 w-4" />
                Generate Forecast
              </>
            )}
          </Button>
        </CardContent>
      </Card>

      {errorMsg && (
        <div className="flex items-center gap-2 rounded-xl border border-destructive/40 bg-destructive/10 px-4 py-3 text-xs text-destructive">
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{errorMsg}</span>
        </div>
      )}

      {runsLoading ? (
        <Skeleton className="h-80 w-full rounded-xl" />
      ) : !latestRun ? (
        <Card className="border-dashed">
          <CardContent className="py-12 text-center">
            <TrendingUp className="mx-auto h-8 w-8 text-muted-foreground/50" />
            <p className="mt-3 text-sm font-medium text-foreground">
              No forecast runs for this dataset yet
            </p>
            <p className="mt-1 text-xs text-muted-foreground">
              Click &ldquo;Generate Forecast&rdquo; to evaluate a chronological
              train/test split and project future periods.
            </p>
          </CardContent>
        </Card>
      ) : (
        <>
          {/* Evaluation Cards */}
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
            <Card>
              <CardContent className="p-4">
                <p className="text-xs text-muted-foreground">Model Selected</p>
                <p className="mt-1 truncate text-sm font-semibold text-foreground">
                  {latestRun.modelUsed}
                </p>
                <Badge variant="secondary" className="mt-1.5">
                  {latestRun.engine}
                </Badge>
              </CardContent>
            </Card>
            <Card>
              <CardContent className="p-4">
                <p className="text-xs text-muted-foreground">Chronological Split</p>
                <p className="mt-1 font-display text-xl font-semibold tabular-nums">
                  {latestRun.evaluation.trainSize} / {latestRun.evaluation.testSize}
                </p>
                <p className="mt-1 text-[11px] text-muted-foreground">
                  Train / Test months
                </p>
              </CardContent>
            </Card>
            <Card>
              <CardContent className="p-4">
                <p className="text-xs text-muted-foreground">Test MAE</p>
                <p className="mt-1 font-display text-xl font-semibold tabular-nums">
                  {latestRun.evaluation.mae.toLocaleString()}
                </p>
              </CardContent>
            </Card>
            <Card>
              <CardContent className="p-4">
                <p className="text-xs text-muted-foreground">Test RMSE</p>
                <p className="mt-1 font-display text-xl font-semibold tabular-nums">
                  {latestRun.evaluation.rmse.toLocaleString()}
                </p>
              </CardContent>
            </Card>
            <Card>
              <CardContent className="p-4">
                <p className="text-xs text-muted-foreground">Test MAPE</p>
                <p className="mt-1 font-display text-xl font-semibold tabular-nums">
                  {latestRun.evaluation.mape !== null
                    ? `${latestRun.evaluation.mape.toFixed(1)}%`
                    : "—"}
                </p>
              </CardContent>
            </Card>
          </div>

          {/* Chart */}
          <Card>
            <CardHeader>
              <CardTitle>
                {latestRun.metric} Historical vs. {latestRun.horizonMonths}-Month Forecast
              </CardTitle>
              <CardDescription>
                Includes 95% upper and lower prediction bounds
              </CardDescription>
            </CardHeader>
            <CardContent>
              <EChart option={chartOption} height={330} />
              <div className="mt-4 flex items-start gap-2 rounded-lg border border-border/70 bg-background/60 px-3.5 py-2.5 text-[11px] text-muted-foreground">
                <Info className="mt-0.5 h-3.5 w-3.5 shrink-0 text-primary" />
                <span>{latestRun.disclaimer}</span>
              </div>
            </CardContent>
          </Card>

          {/* Forecast Values Table */}
          <Card>
            <CardHeader>
              <CardTitle>Predicted Periods</CardTitle>
            </CardHeader>
            <CardContent>
              <div className="overflow-x-auto rounded-xl border border-border">
                <table className="w-full border-collapse text-left text-xs">
                  <thead>
                    <tr className="border-b border-border bg-muted/40 text-muted-foreground">
                      <th className="px-4 py-3 font-medium">Period</th>
                      <th className="px-4 py-3 font-medium text-right">Predicted</th>
                      <th className="px-4 py-3 font-medium text-right">Lower Bound (95%)</th>
                      <th className="px-4 py-3 font-medium text-right">Upper Bound (95%)</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border/70">
                    {latestRun.predictions.map((p) => (
                      <tr key={p.period} className="hover:bg-muted/20">
                        <td className="px-4 py-2.5 font-medium text-foreground">
                          {p.label}
                        </td>
                        <td className="px-4 py-2.5 text-right font-semibold tabular-nums text-cyan-500">
                          {p.predictedValue.toLocaleString()}
                        </td>
                        <td className="px-4 py-2.5 text-right tabular-nums text-muted-foreground">
                          {p.lowerBound.toLocaleString()}
                        </td>
                        <td className="px-4 py-2.5 text-right tabular-nums text-muted-foreground">
                          {p.upperBound.toLocaleString()}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </CardContent>
          </Card>
        </>
      )}
    </div>
  );
}
