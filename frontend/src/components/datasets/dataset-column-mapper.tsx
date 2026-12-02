"use client";

import { useEffect, useState } from "react";
import { Check, Loader2, Save } from "lucide-react";
import {
  COLUMN_TYPE_OPTIONS,
  SEMANTIC_ROLE_OPTIONS,
} from "@/lib/dataset-utils";
import type {
  ColumnDataType,
  ColumnSemanticRole,
  DatasetColumn,
  UpdateColumnMappingItem,
} from "@/types/api";
import { Button } from "@/components/ui/button";

interface DatasetColumnMapperProps {
  columns: DatasetColumn[];
  onSave: (mappings: UpdateColumnMappingItem[]) => Promise<void>;
}

export function DatasetColumnMapper({ columns, onSave }: DatasetColumnMapperProps) {
  const [drafts, setDrafts] = useState<UpdateColumnMappingItem[]>([]);
  const [saving, setSaving] = useState(false);
  const [savedBanner, setSavedBanner] = useState(false);

  useEffect(() => {
    setDrafts(
      columns.map((c) => ({
        columnId: c.id,
        detectedType: c.detectedType,
        semanticRole: c.semanticRole,
        isExcluded: c.isExcluded,
      }))
    );
  }, [columns]);

  const updateDraft = (
    columnId: string,
    patch: Partial<Omit<UpdateColumnMappingItem, "columnId">>
  ) => {
    setSavedBanner(false);
    setDrafts((prev) =>
      prev.map((d) => (d.columnId === columnId ? { ...d, ...patch } : d))
    );
  };

  const handleSave = async () => {
    setSaving(true);
    setSavedBanner(false);
    try {
      await onSave(drafts);
      setSavedBanner(true);
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="text-xs text-muted-foreground">
          Review automatically inferred column types and map columns to business metrics
          (Revenue, Profit, Order Date, etc.).
        </p>
        <div className="flex items-center gap-2.5">
          {savedBanner && (
            <span className="inline-flex items-center gap-1 text-xs font-medium text-emerald-500">
              <Check className="h-3.5 w-3.5" />
              Mappings saved
            </span>
          )}
          <Button type="button" size="sm" onClick={handleSave} disabled={saving}>
            {saving ? (
              <>
                <Loader2 className="h-3.5 w-3.5 animate-spin" />
                Saving...
              </>
            ) : (
              <>
                <Save className="h-3.5 w-3.5" />
                Save Column Mappings
              </>
            )}
          </Button>
        </div>
      </div>

      <div className="overflow-x-auto rounded-xl border border-border bg-card">
        <table className="w-full border-collapse text-left text-xs">
          <thead>
            <tr className="border-b border-border bg-muted/40 text-muted-foreground">
              <th className="px-4 py-3 font-medium">Column</th>
              <th className="px-4 py-3 font-medium">Sample Values</th>
              <th className="px-4 py-3 font-medium">Detected Type</th>
              <th className="px-4 py-3 font-medium">Business Metric Role</th>
              <th className="px-4 py-3 font-medium">Missing / Distinct</th>
              <th className="px-4 py-3 font-medium">Include</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-border/70">
            {columns.map((col) => {
              const draft = drafts.find((d) => d.columnId === col.id);
              if (!draft) return null;

              return (
                <tr key={col.id} className="hover:bg-muted/20">
                  <td className="px-4 py-3">
                    <p className="font-medium text-foreground">{col.name}</p>
                    <p className="font-mono text-[10px] text-muted-foreground">
                      {col.normalizedName}
                    </p>
                  </td>
                  <td className="max-w-[220px] truncate px-4 py-3 text-[11px] text-muted-foreground">
                    {col.sampleValues.length > 0
                      ? col.sampleValues.slice(0, 3).join(", ")
                      : "—"}
                  </td>
                  <td className="px-4 py-3">
                    <select
                      value={draft.detectedType}
                      onChange={(e) =>
                        updateDraft(col.id, {
                          detectedType: Number(e.target.value) as ColumnDataType,
                        })
                      }
                      aria-label={`Data type for ${col.name}`}
                      className="h-8 rounded-md border border-border bg-background px-2 text-xs text-foreground"
                    >
                      {COLUMN_TYPE_OPTIONS.map((opt) => (
                        <option key={opt.value} value={opt.value}>
                          {opt.label}
                        </option>
                      ))}
                    </select>
                  </td>
                  <td className="px-4 py-3">
                    <select
                      value={draft.semanticRole}
                      onChange={(e) =>
                        updateDraft(col.id, {
                          semanticRole: Number(e.target.value) as ColumnSemanticRole,
                        })
                      }
                      aria-label={`Semantic role for ${col.name}`}
                      className="h-8 rounded-md border border-border bg-background px-2 text-xs text-foreground"
                    >
                      {SEMANTIC_ROLE_OPTIONS.map((opt) => (
                        <option key={opt.value} value={opt.value}>
                          {opt.label}
                        </option>
                      ))}
                    </select>
                  </td>
                  <td className="px-4 py-3 text-[11px] tabular-nums text-muted-foreground">
                    {col.nullCount} null · {col.distinctCount} distinct
                  </td>
                  <td className="px-4 py-3">
                    <input
                      type="checkbox"
                      checked={!draft.isExcluded}
                      onChange={(e) =>
                        updateDraft(col.id, { isExcluded: !e.target.checked })
                      }
                      aria-label={`Include ${col.name}`}
                      className="h-4 w-4 accent-primary"
                    />
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}
