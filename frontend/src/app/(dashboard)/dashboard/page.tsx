"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import {
  AlertCircle,
  Database,
  DollarSign,
  Percent,
  ShoppingBag,
  TrendingUp,
  UploadCloud,
  Wallet,
} from "lucide-react";
import { analyticsService } from "@/services/analytics.service";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { formatCurrency, formatNumber } from "@/lib/utils";
import { KpiCard } from "@/components/dashboard/kpi-card";
import {
  AnalyticsFilterBar,
  type DatePreset,
} from "@/components/analytics/analytics-filter-bar";
import {
  CategoryBreakdownChart,
  RegionPerformanceChart,
  RevenueProfitTrendChart,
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

export default function DashboardPage() {
  const { workspaces, activeWorkspaceId } = useWorkspaceStore();
  const activeWorkspace =
    workspaces.find((w) => w.id === activeWorkspaceId) ?? workspaces[0];
  const workspaceId = activeWorkspace?.id ?? "";

  const [datasetId, setDatasetId] = useState<string>("");
  const [preset, setPreset] = useState<DatePreset>("all");
  const [startDate, setStartDate] = useState<string>("");
  const [endDate, setEndDate] = useState<string>("");

  const { data: overview, isLoading, isError, refetch } = useQuery({
    queryKey: ["analytics-overview", workspaceId, datasetId, startDate, endDate],
    queryFn: () =>
      analyticsService.getOverview({
        workspaceId,
        datasetId: datasetId || undefined,
        startDate: startDate || undefined,
        endDate: endDate || undefined,
        top: 5,
      }),
    enabled: Boolean(workspaceId),
  });

  const handlePresetChange = (nextPreset: DatePreset) => {
    setPreset(nextPreset);
    if (nextPreset === "custom") return;
    const { start, end } = computePresetDates(
      nextPreset,
      overview?.capabilities.dateMax
    );
    setStartDate(start);
    setEndDate(end);
  };

  const handleReset = () => {
    setPreset("all");
    setStartDate("");
    setEndDate("");
  };

  if (isLoading) {
    return (
      <div className="space-y-6">
        <Skeleton className="h-16 w-full rounded-xl" />
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-6">
          {Array.from({ length: 6 }).map((_, i) => (
            <Skeleton key={i} className="h-32 w-full rounded-xl" />
          ))}
        </div>
        <div className="grid gap-4 lg:grid-cols-3">
          <Skeleton className="h-80 w-full rounded-xl lg:col-span-2" />
          <Skeleton className="h-80 w-full rounded-xl" />
        </div>
      </div>
    );
  }

  if (isError) {
    return (
      <Card className="border-destructive/40 bg-destructive/5">
        <CardContent className="flex flex-col items-center justify-center gap-3 p-10 text-center">
          <AlertCircle className="h-8 w-8 text-destructive" />
          <p className="text-sm font-medium text-foreground">
            Unable to load analytics from the backend API.
          </p>
          <p className="text-xs text-muted-foreground">
            Ensure your ASP.NET Core backend is running and connected to PostgreSQL.
          </p>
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
        <CardContent className="flex flex-col items-center justify-center px-6 py-14 text-center">
          <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-primary/15 text-primary">
            <Database className="h-6 w-6" />
          </div>
          <h2 className="mt-4 font-display text-lg font-semibold text-foreground">
            No Imported Datasets Yet
          </h2>
          <p className="mt-2 max-w-md text-xs leading-relaxed text-muted-foreground">
            Upload a CSV or Excel dataset in{" "}
            <strong className="text-foreground">
              {activeWorkspace?.name ?? "this workspace"}
            </strong>{" "}
            and click <strong>Confirm &amp; Import</strong> to populate real-time KPIs,
            revenue trends, and regional breakdowns.
          </p>
          <Link href="/datasets" className="mt-6">
            <Button>
              <UploadCloud className="h-4 w-4" />
              Go to Datasets &amp; Upload CSV
            </Button>
          </Link>
        </CardContent>
      </Card>
    );
  }

  const { kpis } = overview;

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
        }}
        preset={preset}
        onPresetChange={handlePresetChange}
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
        onReset={handleReset}
        filteredRows={overview.filteredRowCount}
        totalRows={overview.totalDatasetRowCount}
      />

      {/* KPI Grid */}
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-6">
        <KpiCard
          title="Total Revenue"
          value={formatCurrency(kpis.totalRevenue)}
          change={kpis.revenueGrowthPercent}
          icon={DollarSign}
        />
        <KpiCard
          title="Total Profit"
          value={formatCurrency(kpis.totalProfit)}
          change={kpis.profitGrowthPercent}
          icon={Wallet}
        />
        <KpiCard
          title="Total Orders"
          value={formatNumber(kpis.totalOrders)}
          change={kpis.ordersGrowthPercent}
          icon={ShoppingBag}
        />
        <KpiCard
          title="Avg Order Value"
          value={`$${kpis.averageOrderValue.toFixed(2)}`}
          change={null}
          icon={TrendingUp}
        />
        <KpiCard
          title="Revenue Growth"
          value={
            kpis.revenueGrowthPercent !== null
              ? `${kpis.revenueGrowthPercent >= 0 ? "+" : ""}${kpis.revenueGrowthPercent.toFixed(1)}%`
              : "—"
          }
          change={kpis.revenueGrowthPercent}
          icon={TrendingUp}
        />
        <KpiCard
          title="Profit Margin"
          value={`${kpis.profitMarginPercent.toFixed(1)}%`}
          change={null}
          icon={Percent}
        />
      </div>

      {/* Main Charts */}
      <div className="grid gap-4 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader>
            <CardTitle>Revenue &amp; Profit Trends</CardTitle>
            <CardDescription>
              Calculated monthly from {overview.datasetName}
            </CardDescription>
          </CardHeader>
          <CardContent>
            <RevenueProfitTrendChart data={overview.monthlyTrends} height={300} />
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Sales by Category</CardTitle>
            <CardDescription>Revenue share across categories</CardDescription>
          </CardHeader>
          <CardContent>
            <CategoryBreakdownChart data={overview.categories} height={300} />
          </CardContent>
        </Card>
      </div>

      {/* Bottom Grid */}
      <div className="grid gap-4 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader>
            <CardTitle>Regional Performance</CardTitle>
            <CardDescription>Revenue and profit comparison by region</CardDescription>
          </CardHeader>
          <CardContent>
            <RegionPerformanceChart data={overview.regions} height={280} />
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="pb-3">
            <div className="flex items-center justify-between">
              <CardTitle>Top Performing Products</CardTitle>
              <Badge variant="secondary">Top {overview.topProducts.length}</Badge>
            </div>
            <CardDescription>Ranked by revenue in selected range</CardDescription>
          </CardHeader>
          <CardContent className="space-y-3">
            {overview.topProducts.length === 0 ? (
              <p className="text-xs text-muted-foreground">
                No product column mapped in this dataset.
              </p>
            ) : (
              overview.topProducts.map((product) => (
                <div
                  key={product.product}
                  className="flex items-center justify-between gap-2 text-xs"
                >
                  <div className="min-w-0">
                    <p className="truncate font-medium text-foreground">
                      {product.product}
                    </p>
                    <p className="truncate text-[11px] text-muted-foreground">
                      {product.category} · {formatNumber(product.orders)} orders
                    </p>
                  </div>
                  <div className="shrink-0 text-right tabular-nums">
                    <p className="font-medium text-foreground">
                      {formatCurrency(product.revenue)}
                    </p>
                    <p className="text-[11px] text-emerald-500 dark:text-emerald-400">
                      {product.profitMarginPercent.toFixed(1)}% margin
                    </p>
                  </div>
                </div>
              ))
            )}
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
