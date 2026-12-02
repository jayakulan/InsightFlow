"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowRight,
  Database,
  FileSpreadsheet,
  Search,
  Trash2,
} from "lucide-react";
import { datasetService } from "@/services/dataset.service";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { DATASET_STATUS_META, formatBytes } from "@/lib/dataset-utils";
import { formatNumber } from "@/lib/utils";
import { DatasetUploadDropzone } from "@/components/datasets/dataset-upload-dropzone";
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

export default function DatasetsPage() {
  const router = useRouter();
  const queryClient = useQueryClient();
  const { activeWorkspaceId, workspaces } = useWorkspaceStore();
  const activeWorkspace =
    workspaces.find((w) => w.id === activeWorkspaceId) ?? workspaces[0];
  const workspaceId = activeWorkspace?.id ?? "";

  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<string>("all");

  const { data: datasets, isLoading, isError } = useQuery({
    queryKey: ["datasets", workspaceId],
    queryFn: () => datasetService.getAll(workspaceId),
    enabled: Boolean(workspaceId),
  });

  const deleteMutation = useMutation({
    mutationFn: (datasetId: string) => datasetService.delete(datasetId, workspaceId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["datasets", workspaceId] });
    },
  });

  const filtered = useMemo(() => {
    const list = datasets ?? [];
    return list.filter((d) => {
      const matchesSearch =
        !search.trim() ||
        d.name.toLowerCase().includes(search.toLowerCase()) ||
        d.originalFileName.toLowerCase().includes(search.toLowerCase());
      const matchesStatus =
        statusFilter === "all" || String(d.status) === statusFilter;
      return matchesSearch && matchesStatus;
    });
  }, [datasets, search, statusFilter]);

  const stats = useMemo(() => {
    const list = datasets ?? [];
    const totalRows = list.reduce((acc, d) => acc + d.rowCount, 0);
    const importedCount = list.filter((d) => d.status === 3).length;
    const avgQuality =
      list.length === 0
        ? 0
        : list.reduce((acc, d) => acc + d.qualityScore, 0) / list.length;
    return {
      count: list.length,
      totalRows,
      importedCount,
      avgQuality,
    };
  }, [datasets]);

  return (
    <div className="space-y-6">
      {/* Workspace Summary Row */}
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">Workspace Datasets</p>
            <p className="mt-1 font-display text-2xl font-semibold tabular-nums">
              {stats.count}
            </p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">Imported Datasets</p>
            <p className="mt-1 font-display text-2xl font-semibold tabular-nums">
              {stats.importedCount}
            </p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">Total Rows Stored</p>
            <p className="mt-1 font-display text-2xl font-semibold tabular-nums">
              {formatNumber(stats.totalRows)}
            </p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-muted-foreground">Avg Quality Score</p>
            <p className="mt-1 font-display text-2xl font-semibold tabular-nums">
              {stats.avgQuality.toFixed(1)}%
            </p>
          </CardContent>
        </Card>
      </div>

      {/* Upload Dropzone Card */}
      <Card>
        <CardHeader>
          <CardTitle>Upload New Dataset</CardTitle>
          <CardDescription>
            Upload CSV or Excel files into{" "}
            <strong className="font-medium text-foreground">
              {activeWorkspace?.name ?? "active workspace"}
            </strong>{" "}
            for schema detection, quality checks, and PostgreSQL import.
          </CardDescription>
        </CardHeader>
        <CardContent>
          {workspaceId ? (
            <DatasetUploadDropzone
              workspaceId={workspaceId}
              onUploaded={(created) => {
                queryClient.invalidateQueries({ queryKey: ["datasets", workspaceId] });
                router.push(`/datasets/${created.id}`);
              }}
            />
          ) : (
            <p className="text-xs text-muted-foreground">
              Select or create a workspace in Settings to upload datasets.
            </p>
          )}
        </CardContent>
      </Card>

      {/* Dataset List */}
      <Card>
        <CardHeader className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <CardTitle>Dataset History</CardTitle>
            <CardDescription>
              Inspect previews, adjust column mappings, and confirm imports.
            </CardDescription>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <div className="relative">
              <Search className="pointer-events-none absolute left-2.5 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-muted-foreground" />
              <Input
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Filter datasets..."
                className="h-8 w-48 pl-8 text-xs"
              />
            </div>
            <select
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              aria-label="Filter by status"
              className="h-8 rounded-md border border-border bg-background px-2.5 text-xs text-foreground"
            >
              <option value="all">All Statuses</option>
              <option value="2">Ready to Import</option>
              <option value="3">Imported</option>
              <option value="4">Failed</option>
            </select>
          </div>
        </CardHeader>

        <CardContent>
          {isLoading ? (
            <div className="space-y-3">
              {Array.from({ length: 3 }).map((_, idx) => (
                <Skeleton key={idx} className="h-16 w-full" />
              ))}
            </div>
          ) : isError ? (
            <div className="rounded-xl border border-destructive/40 bg-destructive/10 p-4 text-xs text-destructive">
              Failed to load datasets. Make sure the backend API is running and
              migrations are applied.
            </div>
          ) : filtered.length === 0 ? (
            <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-border py-12 text-center">
              <Database className="h-8 w-8 text-muted-foreground/50" />
              <p className="mt-3 text-sm font-medium text-foreground">
                No datasets found
              </p>
              <p className="mt-1 text-xs text-muted-foreground">
                Upload a CSV or XLSX file above to start exploring your data.
              </p>
            </div>
          ) : (
            <div className="divide-y divide-border/70 rounded-xl border border-border">
              {filtered.map((ds) => {
                const statusMeta = DATASET_STATUS_META[ds.status] ?? {
                  label: "Unknown",
                  variant: "secondary" as const,
                };
                return (
                  <div
                    key={ds.id}
                    className="flex flex-col justify-between gap-3 p-4 transition-colors hover:bg-muted/20 sm:flex-row sm:items-center"
                  >
                    <div className="flex min-w-0 items-start gap-3">
                      <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-lg bg-primary/15 text-primary">
                        <FileSpreadsheet className="h-5 w-5" />
                      </div>
                      <div className="min-w-0">
                        <div className="flex flex-wrap items-center gap-2">
                          <Link
                            href={`/datasets/${ds.id}`}
                            className="truncate text-sm font-semibold text-foreground hover:text-primary"
                          >
                            {ds.name}
                          </Link>
                          <Badge variant={statusMeta.variant}>
                            {statusMeta.label}
                          </Badge>
                        </div>
                        <p className="mt-0.5 truncate text-xs text-muted-foreground">
                          {ds.originalFileName} · {formatBytes(ds.fileSizeBytes)} ·{" "}
                          {formatNumber(ds.rowCount)} rows × {ds.columnCount} cols ·
                          Quality{" "}
                          <strong className="text-foreground">
                            {ds.qualityScore.toFixed(1)}%
                          </strong>
                        </p>
                      </div>
                    </div>

                    <div className="flex shrink-0 items-center gap-2">
                      <Link href={`/datasets/${ds.id}`}>
                        <Button size="sm" variant="outline">
                          Inspect &amp; Map
                          <ArrowRight className="h-3.5 w-3.5" />
                        </Button>
                      </Link>
                      <Button
                        type="button"
                        size="icon"
                        variant="ghost"
                        aria-label={`Delete ${ds.name}`}
                        disabled={deleteMutation.isPending}
                        onClick={() => {
                          if (
                            window.confirm(
                              `Delete "${ds.name}" and all imported rows?`
                            )
                          ) {
                            deleteMutation.mutate(ds.id);
                          }
                        }}
                        className="text-muted-foreground hover:text-destructive"
                      >
                        <Trash2 className="h-4 w-4" />
                      </Button>
                    </div>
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
