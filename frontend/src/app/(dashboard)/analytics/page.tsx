"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useMutation, useQuery } from "@tanstack/react-query";
import {
  AlertCircle,
  ArrowLeftRight,
  Database,
  Loader2,
  UploadCloud,
} from "lucide-react";
import { analyticsService } from "@/services/analytics.service";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { formatCurrency, formatNumber } from "@/lib/utils";
import {
  AnalyticsFilterBar,
  type DatePreset,
} from "@/components/analytics/analytics-filter-bar";
import {
  CategoryBreakdownChart,
  MonthlyMarginComparisonChart,
  RegionPerformanceChart,
} from "@/components/analytics/analytics-charts";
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

function computePresetDates(preset: DatePreset, anchorMaxDate?: string | null) {
  if (preset === "all") return { start: "", end: "" };
  const endObj = anchorMaxDate ? new Date(`${anchorMaxDate}T00:00:00`) : new Date();
  const end = endObj.toISOString().slice(0, 10);
  const startObj = new Date(endObj);

  if (preset === "30d") startObj.setDate(startObj.getDate() - 30);
  else if (preset === "90d") startObj.setDate(startObj.getDate() - 90);
  else if (preset === "12m") startObj.setFullYear(startObj.getFullYear() - 1);
  else if (preset === "ytd") startObj.setMonth(0, 1);

  return { start: startObj.toISOString().slice(0, 10), end };
}

function DeltaBadge({ value, suffix = "%" }: { value: number | null; suffix?: string }) {
  if (value === null) return <Badge variant="secondary">N/A</Badge>;
  const positive = value >= 0;
  return (
    <Badge variant={positive ? "success" : "destructive"}>
      {positive ? "+" : ""}
      {value.toFixed(1)}
      {suffix}
    </Badge>
  );
}

export default function AnalyticsPage() {
  const { workspaces, activeWorkspaceId } = useWorkspaceStore();
  const activeWorkspace =
    workspaces.find((w) => w.id === activeWorkspaceId) ?? workspaces[0];
  const workspaceId = activeWorkspace?.id ?? "";

  const [datasetId, setDatasetId] = useState("");
  const [preset, setPreset] = useState<DatePreset>("all");
  const [startDate, setStartDate] = useState("");
  const [endDate, setEndDate] = useState("");

  // Period comparison window state
  const [periodAStart, setPeriodAStart] = useState("");
  const [periodAEnd, setPeriodAEnd] = useState("");
  const [periodBStart, setPeriodBStart] = useState("");
  const [periodBEnd, setPeriodBEnd] = useState("");

  const { data: overview, isLoading, isError, refetch } = useQuery({
    queryKey: ["analytics-deep", workspaceId, datasetId, startDate, endDate],
    queryFn: () =>
      analyticsService.getOverview({
        workspaceId,
        datasetId: datasetId || undefined,
        startDate: startDate || undefined,
        endDate: endDate || undefined,
        top: 15,
      }),
    enabled: Boolean(workspaceId),
  });

  // Pre-populate period A & B cleanly when a dataset with >=2 months loads
  useEffect(() => {
    if (!overview?.monthlyTrends || overview.monthlyTrends.length < 2) return;
    if (periodAStart && periodBStart) return;

    const prevMonth = overview.monthlyTrends[overview.monthlyTrends.length - 2];
    const currMonth = overview.monthlyTrends[overview.monthlyTrends.length - 1];

    const [py, pm] = prevMonth.monthKey.split("-").map(Number);
    const [cy, cm] = currMonth.monthKey.split("-").map(Number);
    const prevLastDay = new Date(py, pm, 0).getDate();
    const currLastDay = new Date(cy, cm, 0).getDate();

    setPeriodAStart(`${prevMonth.monthKey}-01`);
    setPeriodAEnd(`${prevMonth.monthKey}-${String(prevLastDay).padStart(2, "0")}`);
    setPeriodBStart(`${currMonth.monthKey}-01`);
    setPeriodBEnd(`${currMonth.monthKey}-${String(currLastDay).padStart(2, "0")}`);
  }, [overview?.monthlyTrends, periodAStart, periodBStart]);

  const compareMutation = useMutation({
    mutationFn: () =>
      analyticsService.comparePeriods({
        workspaceId,
        datasetId: datasetId || overview?.datasetId || undefined,
        periodAStart,
        periodAEnd,
        periodBStart,
        periodBEnd,
      }),
  });

  if (isLoading) {
    return (
      <div className="space-y-6">
        <Skeleton className="h-16 w-full rounded-xl" />
        <Skeleton className="h-80 w-full rounded-xl" />
        <Skeleton className="h-64 w-full rounded-xl" />
      </div>
    );
  }

  if (isError) {
    return (
      <Card className="border-destructive/40 bg-destructive/5">
        <CardContent className="flex flex-col items-center gap-3 p-10 text-center">
          <AlertCircle className="h-8 w-8 text-destructive" />
          <p className="text-sm font-medium">Failed to load deep analytics.</p>
          <Button size="sm" variant="outline" onClick={() => refetch()}>
            Retry
          </Button>
        </CardContent>
      </Card>
    );
  }

  if (!overview || !overview.hasImportedDatasets) {
    return (
      <Card className="mx-auto max-w-2xl border-dashed">
        <CardContent className="flex flex-col items-center px-6 py-14 text-center">
          <Database className="h-10 w-10 text-primary" />
          <h2 className="mt-4 font-display text-lg font-semibold">
            Import a Dataset to Run Deep Analytics
          </h2>
          <p className="mt-2 max-w-md text-xs text-muted-foreground">
            Upload and confirm a dataset first to inspect monthly margin comparisons,
            product leaderboards, regional metrics, and period-over-period comparisons.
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
      <AnalyticsFilterBar
        datasets={overview.availableDatasets}
        selectedDatasetId={datasetId || overview.datasetId || ""}
        onDatasetChange={(id) => {
          setDatasetId(id);
          setPreset("all");
          setStartDate("");
          setEndDate("");
          setPeriodAStart("");
          setPeriodBStart("");
        }}
        preset={preset}
        onPresetChange={(p) => {
          setPreset(p);
          if (p === "custom") return;
          const { start, end } = computePresetDates(p, overview.capabilities.dateMax);
          setStartDate(start);
          setEndDate(end);
        }}
        startDate={startDate}
        endDate={endDate}
        onStartDateChange={(val) => {
          setPreset("custom");
          setStartDate(val);
        }}
        onEndDateChange={(val) => {
          setPreset("custom");
          setEndDate(val);
        }}
        onReset={() => {
          setPreset("all");
          setStartDate("");
          setEndDate("");
        }}
        filteredRows={overview.filteredRowCount}
        totalRows={overview.totalDatasetRowCount}
      />

      {/* Monthly Performance Comparison Chart */}
      <Card>
        <CardHeader>
          <CardTitle>Monthly Revenue vs. Profit Margin</CardTitle>
          <CardDescription>
            Monthly revenue bars overlaid with profit margin percentage
          </CardDescription>
        </CardHeader>
        <CardContent>
          <MonthlyMarginComparisonChart data={overview.monthlyTrends} height={320} />
        </CardContent>
      </Card>

      {/* Period-over-Period Comparison */}
      <Card>
        <CardHeader className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <CardTitle>Period-over-Period Comparison</CardTitle>
            <CardDescription>
              Compare any two date windows on {overview.datasetName}
            </CardDescription>
          </div>
          <Button
            type="button"
            size="sm"
            disabled={
              compareMutation.isPending ||
              !periodAStart ||
              !periodAEnd ||
              !periodBStart ||
              !periodBEnd
            }
            onClick={() => compareMutation.mutate()}
          >
            {compareMutation.isPending ? (
              <>
                <Loader2 className="h-3.5 w-3.5 animate-spin" />
                Comparing...
              </>
            ) : (
              <>
                <ArrowLeftRight className="h-3.5 w-3.5" />
                Compare Periods
              </>
            )}
          </Button>
        </CardHeader>
        <CardContent className="space-y-5">
          <div className="grid gap-4 md:grid-cols-2">
            <div className="space-y-2 rounded-lg border border-border bg-background/50 p-3.5">
              <p className="text-xs font-medium text-muted-foreground">
                Baseline Period (Period A)
              </p>
              <div className="flex flex-wrap items-center gap-2">
                <input
                  type="date"
                  value={periodAStart}
                  onChange={(e) => setPeriodAStart(e.target.value)}
                  className="h-8 rounded-md border border-border bg-card px-2 text-xs"
                />
                <span className="text-xs text-muted-foreground">to</span>
                <input
                  type="date"
                  value={periodAEnd}
                  onChange={(e) => setPeriodAEnd(e.target.value)}
                  className="h-8 rounded-md border border-border bg-card px-2 text-xs"
                />
              </div>
            </div>

            <div className="space-y-2 rounded-lg border border-border bg-background/50 p-3.5">
              <p className="text-xs font-medium text-muted-foreground">
                Target Period (Period B)
              </p>
              <div className="flex flex-wrap items-center gap-2">
                <input
                  type="date"
                  value={periodBStart}
                  onChange={(e) => setPeriodBStart(e.target.value)}
                  className="h-8 rounded-md border border-border bg-card px-2 text-xs"
                />
                <span className="text-xs text-muted-foreground">to</span>
                <input
                  type="date"
                  value={periodBEnd}
                  onChange={(e) => setPeriodBEnd(e.target.value)}
                  className="h-8 rounded-md border border-border bg-card px-2 text-xs"
                />
              </div>
            </div>
          </div>

          {compareMutation.data && (
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
              <div className="rounded-lg border border-border bg-background/60 p-3.5">
                <p className="text-[11px] text-muted-foreground">Revenue</p>
                <p className="mt-1 font-display text-lg font-semibold tabular-nums">
                  {formatCurrency(compareMutation.data.periodB.totalRevenue)}
                </p>
                <div className="mt-1.5 flex items-center justify-between text-[11px]">
                  <span className="text-muted-foreground">
                    vs {formatCurrency(compareMutation.data.periodA.totalRevenue)}
                  </span>
                  <DeltaBadge value={compareMutation.data.revenueDeltaPercent} />
                </div>
              </div>

              <div className="rounded-lg border border-border bg-background/60 p-3.5">
                <p className="text-[11px] text-muted-foreground">Profit</p>
                <p className="mt-1 font-display text-lg font-semibold tabular-nums">
                  {formatCurrency(compareMutation.data.periodB.totalProfit)}
                </p>
                <div className="mt-1.5 flex items-center justify-between text-[11px]">
                  <span className="text-muted-foreground">
                    vs {formatCurrency(compareMutation.data.periodA.totalProfit)}
                  </span>
                  <DeltaBadge value={compareMutation.data.profitDeltaPercent} />
                </div>
              </div>

              <div className="rounded-lg border border-border bg-background/60 p-3.5">
                <p className="text-[11px] text-muted-foreground">Orders</p>
                <p className="mt-1 font-display text-lg font-semibold tabular-nums">
                  {formatNumber(compareMutation.data.periodB.totalOrders)}
                </p>
                <div className="mt-1.5 flex items-center justify-between text-[11px]">
                  <span className="text-muted-foreground">
                    vs {formatNumber(compareMutation.data.periodA.totalOrders)}
                  </span>
                  <DeltaBadge value={compareMutation.data.ordersDeltaPercent} />
                </div>
              </div>

              <div className="rounded-lg border border-border bg-background/60 p-3.5">
                <p className="text-[11px] text-muted-foreground">Avg Order Value</p>
                <p className="mt-1 font-display text-lg font-semibold tabular-nums">
                  ${compareMutation.data.periodB.averageOrderValue.toFixed(2)}
                </p>
                <div className="mt-1.5 flex items-center justify-between text-[11px]">
                  <span className="text-muted-foreground">
                    vs ${compareMutation.data.periodA.averageOrderValue.toFixed(2)}
                  </span>
                  <DeltaBadge value={compareMutation.data.aovDeltaPercent} />
                </div>
              </div>

              <div className="rounded-lg border border-border bg-background/60 p-3.5">
                <p className="text-[11px] text-muted-foreground">Profit Margin</p>
                <p className="mt-1 font-display text-lg font-semibold tabular-nums">
                  {compareMutation.data.periodB.profitMarginPercent.toFixed(1)}%
                </p>
                <div className="mt-1.5 flex items-center justify-between text-[11px]">
                  <span className="text-muted-foreground">
                    vs {compareMutation.data.periodA.profitMarginPercent.toFixed(1)}%
                  </span>
                  <DeltaBadge
                    value={compareMutation.data.marginDeltaPoints}
                    suffix=" pts"
                  />
                </div>
              </div>
            </div>
          )}
        </CardContent>
      </Card>

      {/* Category & Region Breakdown Charts */}
      <div className="grid gap-4 lg:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Category Performance</CardTitle>
            <CardDescription>Revenue share by category</CardDescription>
          </CardHeader>
          <CardContent>
            <CategoryBreakdownChart data={overview.categories} height={280} />
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Regional Performance</CardTitle>
            <CardDescription>Revenue vs profit across regions</CardDescription>
          </CardHeader>
          <CardContent>
            <RegionPerformanceChart data={overview.regions} height={280} />
          </CardContent>
        </Card>
      </div>

      {/* Product Performance Leaderboard Table */}
      <Card>
        <CardHeader>
          <CardTitle>Product Performance Breakdown</CardTitle>
          <CardDescription>
            Top {overview.topProducts.length} products ranked by revenue
          </CardDescription>
        </CardHeader>
        <CardContent>
          <div className="overflow-x-auto rounded-xl border border-border">
            <table className="w-full border-collapse text-left text-xs">
              <thead>
                <tr className="border-b border-border bg-muted/40 text-muted-foreground">
                  <th className="px-4 py-3 font-medium">Product</th>
                  <th className="px-4 py-3 font-medium">Category</th>
                  <th className="px-4 py-3 font-medium text-right">Orders</th>
                  <th className="px-4 py-3 font-medium text-right">Units</th>
                  <th className="px-4 py-3 font-medium text-right">Revenue</th>
                  <th className="px-4 py-3 font-medium text-right">Profit</th>
                  <th className="px-4 py-3 font-medium text-right">Margin</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border/70">
                {overview.topProducts.map((p) => (
                  <tr key={p.product} className="hover:bg-muted/20">
                    <td className="px-4 py-2.5 font-medium text-foreground">
                      {p.product}
                    </td>
                    <td className="px-4 py-2.5 text-muted-foreground">{p.category}</td>
                    <td className="px-4 py-2.5 text-right tabular-nums">
                      {formatNumber(p.orders)}
                    </td>
                    <td className="px-4 py-2.5 text-right tabular-nums">
                      {formatNumber(p.quantity)}
                    </td>
                    <td className="px-4 py-2.5 text-right font-medium tabular-nums">
                      {formatCurrency(p.revenue)}
                    </td>
                    <td className="px-4 py-2.5 text-right tabular-nums">
                      {formatCurrency(p.profit)}
                    </td>
                    <td className="px-4 py-2.5 text-right tabular-nums text-emerald-500">
                      {p.profitMarginPercent.toFixed(1)}%
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </CardContent>
      </Card>
    </div>
  );
}
