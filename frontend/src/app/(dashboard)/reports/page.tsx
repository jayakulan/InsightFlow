"use client";

import { useState } from "react";
import Link from "next/link";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  CheckCircle2,
  Database,
  Download,
  FileSpreadsheet,
  FileText,
  Loader2,
  Sparkles,
  UploadCloud,
} from "lucide-react";
import { datasetService } from "@/services/dataset.service";
import { intelligenceService } from "@/services/intelligence.service";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { useRealtimeStore } from "@/stores/realtime-store";
import type { ReportJobStatus } from "@/types/api";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";

const REPORT_STATUS_META: Record<
  ReportJobStatus,
  { label: string; variant: "secondary" | "warning" | "success" | "destructive" }
> = {
  1: { label: "Queued", variant: "secondary" },
  2: { label: "Generating", variant: "warning" },
  3: { label: "Completed", variant: "success" },
  4: { label: "Failed", variant: "destructive" },
};

export default function ReportsPage() {
  const queryClient = useQueryClient();
  const { workspaces, activeWorkspaceId } = useWorkspaceStore();
  const workspaceId = activeWorkspaceId ?? workspaces[0]?.id ?? "";
  const progressByJobId = useRealtimeStore((s) => s.progressByJobId);

  const [selectedDatasetId, setSelectedDatasetId] = useState("");
  const [title, setTitle] = useState("");
  const [downloadingKey, setDownloadingKey] = useState<string | null>(null);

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

  const { data: reports, isLoading: reportsLoading } = useQuery({
    queryKey: ["reports", workspaceId],
    queryFn: () => intelligenceService.getReports(workspaceId),
    enabled: Boolean(workspaceId),
    refetchInterval: (query) => {
      const list = query.state.data ?? [];
      const hasInFlight = list.some((r) => r.status === 1 || r.status === 2);
      return hasInFlight ? 2000 : false;
    },
  });

  const generateMutation = useMutation({
    mutationFn: () =>
      intelligenceService.generateReport({
        workspaceId,
        datasetId: activeDatasetId,
        title: title.trim() || undefined,
      }),
    onSuccess: () => {
      setTitle("");
      queryClient.invalidateQueries({ queryKey: ["reports", workspaceId] });
    },
  });

  const handleDownload = async (
    reportId: string,
    format: "pdf" | "xlsx",
    reportTitle: string
  ) => {
    const key = `${reportId}-${format}`;
    setDownloadingKey(key);
    try {
      await intelligenceService.downloadReport(
        reportId,
        workspaceId,
        format,
        reportTitle.toLowerCase().replace(/[^a-z0-9]+/g, "-")
      );
    } finally {
      setDownloadingKey(null);
    }
  };

  if (datasetsLoading) {
    return <Skeleton className="h-80 w-full rounded-xl" />;
  }

  if (importedDatasets.length === 0) {
    return (
      <Card className="mx-auto max-w-2xl border-dashed">
        <CardContent className="flex flex-col items-center px-6 py-14 text-center">
          <FileText className="h-10 w-10 text-primary" />
          <h2 className="mt-4 font-display text-lg font-semibold">
            Import a Dataset to Generate Reports
          </h2>
          <p className="mt-2 max-w-md text-xs text-muted-foreground">
            Upload and confirm a dataset first to generate AI executive summaries
            with downloadable PDF and Excel reports.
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
      {/* Generate Report Card */}
      <Card>
        <CardHeader>
          <CardTitle>Generate Executive BI Report</CardTitle>
          <CardDescription>
            Runs asynchronously in the background with live SignalR progress updates,
            combining KPIs, anomalies, forecasts, AI narrative, PDF, and Excel exports.
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-3 sm:flex-row">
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

          <Input
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            placeholder="Custom report title (optional)"
            className="flex-1"
          />

          <Button
            type="button"
            onClick={() => generateMutation.mutate()}
            disabled={generateMutation.isPending}
          >
            {generateMutation.isPending ? (
              <>
                <Loader2 className="h-4 w-4 animate-spin" />
                Queuing...
              </>
            ) : (
              <>
                <Sparkles className="h-4 w-4" />
                Generate Report
              </>
            )}
          </Button>
        </CardContent>
      </Card>

      {/* Reports List */}
      {reportsLoading ? (
        <Skeleton className="h-64 w-full rounded-xl" />
      ) : !reports || reports.length === 0 ? (
        <Card className="border-dashed">
          <CardContent className="py-12 text-center">
            <FileText className="mx-auto h-8 w-8 text-muted-foreground/50" />
            <p className="mt-3 text-sm font-medium text-foreground">
              No executive reports generated yet
            </p>
            <p className="mt-1 text-xs text-muted-foreground">
              Click &ldquo;Generate Report&rdquo; above to create your first PDF +
              Excel executive report.
            </p>
          </CardContent>
        </Card>
      ) : (
        <div className="space-y-4">
          {reports.map((job) => {
            const live = progressByJobId[job.id];
            const progress = live?.progressPercent ?? job.progressPercent;
            const message = live?.message ?? job.progressMessage;
            const meta = REPORT_STATUS_META[job.status] ?? REPORT_STATUS_META[1];
            const inProgress = job.status === 1 || job.status === 2;

            return (
              <Card key={job.id}>
                <CardHeader className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <CardTitle className="text-base">{job.title}</CardTitle>
                      <Badge variant={meta.variant}>{meta.label}</Badge>
                    </div>
                    <CardDescription className="mt-1">
                      Dataset: {job.datasetName} · Requested{" "}
                      {new Date(job.createdAtUtc).toLocaleString()}
                    </CardDescription>
                  </div>

                  {job.status === 3 && (
                    <div className="flex flex-wrap items-center gap-2">
                      {job.hasPdf && (
                        <Button
                          type="button"
                          size="sm"
                          variant="outline"
                          disabled={downloadingKey === `${job.id}-pdf`}
                          onClick={() => handleDownload(job.id, "pdf", job.title)}
                        >
                          <Download className="h-3.5 w-3.5" />
                          PDF
                        </Button>
                      )}
                      {job.hasExcel && (
                        <Button
                          type="button"
                          size="sm"
                          variant="outline"
                          disabled={downloadingKey === `${job.id}-xlsx`}
                          onClick={() => handleDownload(job.id, "xlsx", job.title)}
                        >
                          <FileSpreadsheet className="h-3.5 w-3.5" />
                          Excel (.xlsx)
                        </Button>
                      )}
                    </div>
                  )}
                </CardHeader>

                <CardContent className="space-y-4">
                  {inProgress && (
                    <div className="space-y-1.5">
                      <div className="flex items-center justify-between text-xs">
                        <span className="text-muted-foreground">{message}</span>
                        <span className="font-medium tabular-nums">{progress}%</span>
                      </div>
                      <div className="h-2 w-full overflow-hidden rounded-full bg-secondary">
                        <div
                          className="h-full rounded-full bg-gradient-to-r from-violet-500 to-cyan-400 transition-all duration-300"
                          style={{ width: `${progress}%` }}
                        />
                      </div>
                    </div>
                  )}

                  {job.errorMessage && (
                    <div className="rounded-lg border border-destructive/40 bg-destructive/10 px-3 py-2 text-xs text-destructive">
                      {job.errorMessage}
                    </div>
                  )}

                  {job.executiveSummary && (
                    <div className="rounded-xl border border-border/70 bg-background/60 p-4">
                      <p className="text-[11px] font-semibold uppercase tracking-wider text-primary">
                        Executive Summary
                      </p>
                      <p className="mt-1.5 text-xs leading-relaxed text-foreground/95 sm:text-sm">
                        {job.executiveSummary}
                      </p>
                    </div>
                  )}

                  {job.recommendations.length > 0 && (
                    <div className="space-y-2">
                      <p className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                        Strategic Recommendations
                      </p>
                      <ul className="space-y-1.5 text-xs text-foreground/90">
                        {job.recommendations.map((rec, idx) => (
                          <li key={idx} className="flex items-start gap-2">
                            <CheckCircle2 className="mt-0.5 h-3.5 w-3.5 shrink-0 text-emerald-500" />
                            <span>{rec}</span>
                          </li>
                        ))}
                      </ul>
                    </div>
                  )}
                </CardContent>
              </Card>
            );
          })}
        </div>
      )}
    </div>
  );
}
