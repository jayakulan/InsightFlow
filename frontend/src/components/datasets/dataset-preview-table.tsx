"use client";

import { ChevronLeft, ChevronRight } from "lucide-react";
import { getColumnTypeLabel, getSemanticRoleLabel } from "@/lib/dataset-utils";
import { cn } from "@/lib/utils";
import type { DatasetPreview } from "@/types/api";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";

interface DatasetPreviewTableProps {
  preview: DatasetPreview | undefined;
  isLoading: boolean;
  page: number;
  pageSize: number;
  onPageChange: (nextPage: number) => void;
  onPageSizeChange: (nextSize: number) => void;
}

export function DatasetPreviewTable({
  preview,
  isLoading,
  page,
  pageSize,
  onPageChange,
  onPageSizeChange,
}: DatasetPreviewTableProps) {
  if (isLoading) {
    return (
      <div className="space-y-2.5">
        {Array.from({ length: 6 }).map((_, idx) => (
          <Skeleton key={idx} className="h-10 w-full" />
        ))}
      </div>
    );
  }

  if (!preview || preview.rows.length === 0) {
    return (
      <div className="rounded-xl border border-border bg-background/50 p-8 text-center text-xs text-muted-foreground">
        No rows available to preview in this dataset.
      </div>
    );
  }

  const visibleColumns = preview.columns.filter((c) => !c.isExcluded);

  return (
    <div className="space-y-4">
      <div className="overflow-x-auto rounded-xl border border-border bg-card">
        <table className="w-full border-collapse text-left text-xs">
          <thead>
            <tr className="border-b border-border bg-muted/40">
              <th className="whitespace-nowrap px-3 py-2.5 font-medium text-muted-foreground">
                #
              </th>
              <th className="whitespace-nowrap px-3 py-2.5 font-medium text-muted-foreground">
                Flags
              </th>
              {visibleColumns.map((col) => (
                <th
                  key={col.id}
                  className="whitespace-nowrap px-3 py-2.5 font-medium text-foreground"
                >
                  <div className="flex flex-col gap-1">
                    <span>{col.name}</span>
                    <div className="flex items-center gap-1">
                      <span className="rounded bg-secondary px-1.5 py-0.5 text-[10px] font-normal text-muted-foreground">
                        {getColumnTypeLabel(col.detectedType)}
                      </span>
                      {col.semanticRole !== 0 && (
                        <span className="rounded bg-primary/15 px-1.5 py-0.5 text-[10px] font-medium text-primary">
                          {getSemanticRoleLabel(col.semanticRole)}
                        </span>
                      )}
                    </div>
                  </div>
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-border/70">
            {preview.rows.map((row) => (
              <tr
                key={row.rowIndex}
                className={cn(
                  "transition-colors hover:bg-muted/20",
                  row.isDuplicate && "bg-amber-500/5"
                )}
              >
                <td className="whitespace-nowrap px-3 py-2 font-mono text-[11px] text-muted-foreground tabular-nums">
                  {row.rowIndex}
                </td>
                <td className="whitespace-nowrap px-3 py-2">
                  <div className="flex items-center gap-1">
                    {row.isDuplicate && <Badge variant="warning">Duplicate</Badge>}
                    {row.hasMissingValues && (
                      <Badge variant="destructive">Missing</Badge>
                    )}
                    {!row.isDuplicate && !row.hasMissingValues && (
                      <span className="text-[11px] text-muted-foreground">OK</span>
                    )}
                  </div>
                </td>
                {visibleColumns.map((col) => {
                  const val = row.values[col.name];
                  const isMissing = val === null || val === undefined || val === "";
                  return (
                    <td
                      key={col.id}
                      className={cn(
                        "max-w-[220px] truncate whitespace-nowrap px-3 py-2 tabular-nums",
                        isMissing
                          ? "bg-destructive/10 italic text-destructive"
                          : "text-foreground/90"
                      )}
                      title={isMissing ? "Missing value" : val}
                    >
                      {isMissing ? "null" : val}
                    </td>
                  );
                })}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* Pagination Bar */}
      <div className="flex flex-wrap items-center justify-between gap-3 text-xs text-muted-foreground">
        <div className="flex items-center gap-2">
          <span>
            Showing page <strong className="text-foreground">{preview.page}</strong>{" "}
            of <strong className="text-foreground">{preview.totalPages}</strong> (
            {preview.totalRows} total rows)
          </span>
          <select
            value={pageSize}
            onChange={(e) => onPageSizeChange(Number(e.target.value))}
            aria-label="Rows per page"
            className="h-8 rounded-md border border-border bg-card px-2 text-xs text-foreground"
          >
            {[10, 25, 50, 100].map((size) => (
              <option key={size} value={size}>
                {size} / page
              </option>
            ))}
          </select>
        </div>

        <div className="flex items-center gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => onPageChange(page - 1)}
          >
            <ChevronLeft className="h-3.5 w-3.5" />
            Previous
          </Button>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={page >= preview.totalPages}
            onClick={() => onPageChange(page + 1)}
          >
            Next
            <ChevronRight className="h-3.5 w-3.5" />
          </Button>
        </div>
      </div>
    </div>
  );
}
