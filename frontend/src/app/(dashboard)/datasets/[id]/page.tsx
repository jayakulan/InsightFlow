"use client";

import { use, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowLeft,
  CheckCircle2,
  Columns3,
  History,
  Loader2,
  ShieldCheck,
  Table2,
  Trash2,
} from "lucide-react";
import { datasetService } from "@/services/dataset.service";
import { useWorkspaceStore } from "@/stores/workspace-store";
import {
  DATASET_STATUS_META,
  IMPORT_JOB_STATUS_META,
  formatBytes,
} from "@/lib/dataset-utils";
import { cn, formatNumber } from "@/lib/utils";
import type { UpdateColumnMappingItem } from "@/types/api";
import { DatasetPreviewTable } from "@/components/datasets/dataset-preview-table";
import { DatasetColumnMapper } from "@/components/datasets/dataset-column-mapper";
import { DatasetQualityReportView } from "@/components/datasets/dataset-quality-report";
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

type DetailTab = "preview" | "columns" | "quality" | "history";

export default function DatasetDetailPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id: datasetId } = use(params);
  const router = useRouter();
  const queryClient = useQueryClient();
  const { activeWorkspaceId, workspaces } = useWorkspaceStore();
  const workspaceId =
    activeWorkspaceId ?? workspaces[0]?.id ?? "";

  const [activeTab, setActiveTab] = useState<DetailTab>("preview");
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [removeDuplicates, setRemoveDuplicates] = useState(false);

  const {
    data: dataset,
    isLoading,
    isError,
  } = useQuery({
    queryKey: ["dataset", datasetId, workspaceId],
    queryFn: () => datasetService.getById(datasetId, workspaceId),
    enabled: Boolean(datasetId && workspaceId),
  });

  const { data: preview, isLoading: previewLoading } = useQuery({
    queryKey: ["dataset-preview", datasetId, workspaceId, page, pageSize],
    queryFn: () => datasetService.getPreview(datasetId, workspaceId, page, pageSize),
    enabled: Boolean(datasetId && workspaceId && activeTab === "preview"),
  });

  const { data: qualityReport, isLoading: qualityLoading } = useQuery({
    queryKey: ["dataset-quality", datasetId, workspaceId],
    queryFn: () => datasetService.getQualityReport(datasetId, workspaceId),
    enabled: Boolean(datasetId && workspaceId && activeTab === "quality"),
  });

  const importMutation = useMutation({
    mutationFn: () =>
      datasetService.confirmImport(datasetId, workspaceId, removeDuplicates),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["dataset", datasetId, workspaceId] });
      queryClient.invalidateQueries({ queryKey: ["dataset-preview", datasetId, workspaceId] });
      queryClient.invalidateQueries({ queryKey: ["dataset-quality", datasetId, workspaceId] });
      queryClient.invalidateQueries({ queryKey: ["datasets", workspaceId] });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: () => datasetService.delete(datasetId, workspaceId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["datasets", workspaceId] });
      router.push("/datasets");
    },
  });

  const handleSaveColumns = async (mappings: UpdateColumnMappingItem[]) => {
    await datasetService.updateColumns(datasetId, workspaceId, mappings);
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ["dataset", datasetId, workspaceId] }),
      queryClient.invalidateQueries({ queryKey: ["dataset-preview", datasetId, workspaceId] }),
      queryClient.invalidateQueries({ queryKey: ["dataset-quality", datasetId, workspaceId] }),
    ]);
  };

  if (isLoading) {
    return (
      <div className="space-y-4">
        <Skeleton className="h-24 w-full" />
        <Skeleton className="h-80 w-full" />
      </div>
    );
  }

  if (isError || !dataset) {
    return (
      <Card>
        <CardContent className="p-8 text-center">
          <p className="text-sm font-medium text-foreground">
            Dataset not found in this workspace
          </p>
          <Link href="/datasets" className="mt-4 inline-block">
            <Button variant="outline" size="sm">
              <ArrowLeft className="h-3.5 w-3.5" />
              Back to Datasets
            </Button>
          </Link>
        </CardContent>
      </Card>
    );
  }

  const statusMeta = DATASET_STATUS_META[dataset.status] ?? {
    label: "Unknown",
    variant: "secondary" as const,
  };

  return (
    <div className="space-y-6">
      {/* Header Bar */}
      <div className="flex flex-col justify-between gap-4 rounded-xl border border-border bg-card p-5 lg:flex-row lg:items-center">
        <div className="space-y-1.5">
          <Link
            href="/datasets"
            className="inline-flex items-center gap-1.5 text-xs font-medium text-muted-foreground hover:text-foreground"
          >
            <ArrowLeft className="h-3.5 w-3.5" />
            All Datasets
          </Link>
          <div className="flex flex-wrap items-center gap-2.5">
            <h2 className="font-display text-xl font-semibold text-foreground">
              {dataset.name}
            </h2>
            <Badge variant={statusMeta.variant}>{statusMeta.label}</Badge>
          </div>
          <p className="text-xs text-muted-foreground tabular-nums">
            {dataset.originalFileName} ({formatBytes(dataset.fileSizeBytes)}) ·{" "}
            {formatNumber(dataset.rowCount)} rows · {dataset.columnCount} columns ·{" "}
            Quality {dataset.qualityScore.toFixed(1)}%
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          {dataset.duplicateRowCount > 0 && (
            <label className="flex cursor-pointer items-center gap-2 rounded-lg border border-border bg-background/60 px-3 py-1.5 text-xs text-foreground">
              <input
                type="checkbox"
                checked={removeDuplicates}
                onChange={(e) => setRemoveDuplicates(e.target.checked)}
                className="h-3.5 w-3.5 accent-primary"
              />
              Remove {dataset.duplicateRowCount} duplicate(s)
            </label>
          )}

          <Button
            type="button"
            onClick={() => importMutation.mutate()}
            disabled={importMutation.isPending}
          >
            {importMutation.isPending ? (
              <>
                <Loader2 className="h-4 w-4 animate-spin" />
                Importing...
              </>
            ) : (
              <>
                <CheckCircle2 className="h-4 w-4" />
                {dataset.status === 3 ? "Re-confirm Import" : "Confirm & Import"}
              </>
            )}
          </Button>

          <Button
            type="button"
            variant="outline"
            size="icon"
            aria-label="Delete dataset"
            disabled={deleteMutation.isPending}
            onClick={() => {
              if (window.confirm(`Delete "${dataset.name}" permanently?`)) {
                deleteMutation.mutate();
              }
            }}
            className="text-muted-foreground hover:text-destructive"
          >
            <Trash2 className="h-4 w-4" />
          </Button>
        </div>
      </div>

      {/* Tabs */}
      <div className="flex flex-wrap gap-2 border-b border-border pb-3">
        {(
          [
            { id: "preview", label: "Data Preview", icon: Table2 },
            { id: "columns", label: "Column Mapping", icon: Columns3 },
            { id: "quality", label: "Data Quality Report", icon: ShieldCheck },
            { id: "history", label: "Import History", icon: History },
          ] as const
        ).map((tab) => {
          const Icon = tab.icon;
          const active = activeTab === tab.id;
          return (
            <button
              key={tab.id}
              type="button"
              onClick={() => setActiveTab(tab.id)}
              className={cn(
                "inline-flex items-center gap-2 rounded-lg px-3.5 py-2 text-xs font-medium transition-colors",
                active
                  ? "bg-primary/15 text-primary"
                  : "text-muted-foreground hover:bg-secondary/70 hover:text-foreground"
              )}
            >
              <Icon className="h-3.5 w-3.5" />
              {tab.label}
            </button>
          );
        })}
      </div>

      {/* Tab Content */}
      {activeTab === "preview" && (
        <DatasetPreviewTable
          preview={preview}
          isLoading={previewLoading}
          page={page}
          pageSize={pageSize}
          onPageChange={setPage}
          onPageSizeChange={(nextSize) => {
            setPageSize(nextSize);
            setPage(1);
          }}
        />
      )}

      {activeTab === "columns" && (
        <DatasetColumnMapper
          columns={dataset.columns}
          onSave={handleSaveColumns}
        />
      )}

      {activeTab === "quality" && (
        <DatasetQualityReportView
          report={qualityReport}
          isLoading={qualityLoading}
        />
      )}

      {activeTab === "history" && (
        <Card>
          <CardHeader>
            <CardTitle>Import Jobs</CardTitle>
            <CardDescription>
              Audit history of dataset import confirmations in PostgreSQL.
            </CardDescription>
          </CardHeader>
          <CardContent>
            {dataset.importJobs.length === 0 ? (
              <p className="text-xs text-muted-foreground">
                This dataset has been validated and staged, but not formally
                confirmed as imported yet. Click &ldquo;Confirm &amp; Import&rdquo; above.
              </p>
            ) : (
              <div className="divide-y divide-border/70 rounded-xl border border-border">
                {dataset.importJobs.map((job) => {
                  const meta = IMPORT_JOB_STATUS_META[job.status] ?? {
                    label: "Completed",
                    variant: "success" as const,
                  };
                  return (
                    <div
                      key={job.id}
                      className="flex flex-wrap items-center justify-between gap-3 p-4 text-xs"
                    >
                      <div className="space-y-1">
                        <div className="flex items-center gap-2">
                          <Badge variant={meta.variant}>{meta.label}</Badge>
                          <span className="font-mono text-[11px] text-muted-foreground">
                            {job.id}
                          </span>
                        </div>
                        <p className="text-muted-foreground tabular-nums">
                          Processed {job.rowsProcessed} rows · Imported{" "}
                          {job.rowsImported} rows · Duplicates skipped{" "}
                          {job.duplicatesSkipped}
                        </p>
                      </div>
                      <span className="text-[11px] text-muted-foreground">
                        {new Date(job.startedAtUtc).toLocaleString()}
                      </span>
                    </div>
                  );
                })}
              </div>
            )}
          </CardContent>
        </Card>
      )}
    </div>
  );
}
