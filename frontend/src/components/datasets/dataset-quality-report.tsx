"use client";

import { AlertCircle, CheckCircle2, ShieldCheck } from "lucide-react";
import { getColumnTypeLabel, getSemanticRoleLabel } from "@/lib/dataset-utils";
import type { DatasetQualityReport } from "@/types/api";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";

interface DatasetQualityReportViewProps {
  report: DatasetQualityReport | undefined;
  isLoading: boolean;
}

export function DatasetQualityReportView({
  report,
  isLoading,
}: DatasetQualityReportViewProps) {
  if (isLoading) {
    return (
      <div className="space-y-4">
        <Skeleton className="h-28 w-full" />
        <Skeleton className="h-56 w-full" />
      </div>
    );
  }

  if (!report) {
    return (
      <div className="rounded-xl border border-border bg-card p-6 text-xs text-muted-foreground">
        Quality report is unavailable.
      </div>
    );
  }

  return (
    <div className="space-y-6">
      {/* Top Quality Metrics */}
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">Overall Quality Score</p>
            <p className="mt-1.5 font-display text-2xl font-semibold text-foreground tabular-nums">
              {report.qualityScore.toFixed(1)}%
            </p>
            <div className="mt-2 h-1.5 w-full overflow-hidden rounded-full bg-secondary">
              <div
                className="h-full rounded-full bg-gradient-to-r from-violet-500 to-emerald-400"
                style={{ width: `${Math.min(100, report.qualityScore)}%` }}
              />
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">Completeness</p>
            <p className="mt-1.5 font-display text-2xl font-semibold text-foreground tabular-nums">
              {report.completenessPercentage.toFixed(1)}%
            </p>
            <p className="mt-1 text-[11px] text-muted-foreground tabular-nums">
              {report.missingValueCount} missing cell(s) out of {report.totalCells}
            </p>
          </CardContent>
        </Card>

        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">Row Uniqueness</p>
            <p className="mt-1.5 font-display text-2xl font-semibold text-foreground tabular-nums">
              {report.uniquenessPercentage.toFixed(1)}%
            </p>
            <p className="mt-1 text-[11px] text-muted-foreground tabular-nums">
              {report.duplicateRowCount} duplicate row(s) detected
            </p>
          </CardContent>
        </Card>

        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">Schema Size</p>
            <p className="mt-1.5 font-display text-2xl font-semibold text-foreground tabular-nums">
              {report.totalRows} × {report.totalColumns}
            </p>
            <p className="mt-1 text-[11px] text-muted-foreground">
              Rows × Columns
            </p>
          </CardContent>
        </Card>
      </div>

      {/* Recommendations */}
      <Card>
        <CardHeader className="pb-3">
          <div className="flex items-center gap-2">
            <ShieldCheck className="h-4 w-4 text-primary" />
            <CardTitle>Quality Findings &amp; Recommendations</CardTitle>
          </div>
        </CardHeader>
        <CardContent className="space-y-2">
          {report.recommendations.map((rec, idx) => {
            const isHealthy = rec.toLowerCase().includes("ready for import");
            return (
              <div
                key={idx}
                className="flex items-start gap-2.5 rounded-lg border border-border/70 bg-background/60 px-3.5 py-2.5 text-xs"
              >
                {isHealthy ? (
                  <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-emerald-500" />
                ) : (
                  <AlertCircle className="mt-0.5 h-4 w-4 shrink-0 text-amber-500" />
                )}
                <span className="text-foreground/90">{rec}</span>
              </div>
            );
          })}
        </CardContent>
      </Card>

      {/* Per-column quality breakdown */}
      <div className="overflow-x-auto rounded-xl border border-border bg-card">
        <table className="w-full border-collapse text-left text-xs">
          <thead>
            <tr className="border-b border-border bg-muted/40 text-muted-foreground">
              <th className="px-4 py-3 font-medium">Column</th>
              <th className="px-4 py-3 font-medium">Type</th>
              <th className="px-4 py-3 font-medium">Metric Role</th>
              <th className="px-4 py-3 font-medium">Missing Cells</th>
              <th className="px-4 py-3 font-medium">Missing %</th>
              <th className="px-4 py-3 font-medium">Distinct Values</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-border/70">
            {report.columns.map((col) => (
              <tr key={col.name} className="hover:bg-muted/20">
                <td className="px-4 py-2.5 font-medium text-foreground">{col.name}</td>
                <td className="px-4 py-2.5 text-muted-foreground">
                  {getColumnTypeLabel(col.detectedType)}
                </td>
                <td className="px-4 py-2.5 text-muted-foreground">
                  {getSemanticRoleLabel(col.semanticRole)}
                </td>
                <td className="px-4 py-2.5 tabular-nums">
                  <span
                    className={
                      col.nullCount > 0 ? "font-medium text-amber-500" : "text-muted-foreground"
                    }
                  >
                    {col.nullCount}
                  </span>
                </td>
                <td className="px-4 py-2.5 tabular-nums text-muted-foreground">
                  {col.missingPercentage.toFixed(1)}%
                </td>
                <td className="px-4 py-2.5 tabular-nums text-muted-foreground">
                  {col.distinctCount}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
