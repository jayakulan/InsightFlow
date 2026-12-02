"use client";

import { Calendar, Database, RotateCcw } from "lucide-react";
import type { AnalyticsDatasetOption } from "@/types/api";
import { Button } from "@/components/ui/button";

export type DatePreset = "all" | "30d" | "90d" | "12m" | "ytd" | "custom";

interface AnalyticsFilterBarProps {
  datasets: AnalyticsDatasetOption[];
  selectedDatasetId: string;
  onDatasetChange: (id: string) => void;
  preset: DatePreset;
  onPresetChange: (preset: DatePreset) => void;
  startDate: string;
  endDate: string;
  onStartDateChange: (val: string) => void;
  onEndDateChange: (val: string) => void;
  onReset: () => void;
  filteredRows?: number;
  totalRows?: number;
}

export function AnalyticsFilterBar({
  datasets,
  selectedDatasetId,
  onDatasetChange,
  preset,
  onPresetChange,
  startDate,
  endDate,
  onStartDateChange,
  onEndDateChange,
  onReset,
  filteredRows,
  totalRows,
}: AnalyticsFilterBarProps) {
  return (
    <div className="flex flex-col gap-3 rounded-xl border border-border bg-card p-4 lg:flex-row lg:items-center lg:justify-between">
      <div className="flex flex-wrap items-center gap-3">
        {/* Dataset Selector */}
        <div className="flex items-center gap-2 rounded-lg border border-border bg-background/60 px-3 py-1.5 text-xs">
          <Database className="h-3.5 w-3.5 text-primary" />
          <span className="text-muted-foreground">Dataset:</span>
          <select
            value={selectedDatasetId}
            onChange={(e) => onDatasetChange(e.target.value)}
            aria-label="Select dataset"
            className="bg-transparent font-medium text-foreground focus:outline-none"
          >
            {datasets.map((ds) => (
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

        {/* Date Preset Selector */}
        <div className="flex items-center gap-2 rounded-lg border border-border bg-background/60 px-3 py-1.5 text-xs">
          <Calendar className="h-3.5 w-3.5 text-muted-foreground" />
          <select
            value={preset}
            onChange={(e) => onPresetChange(e.target.value as DatePreset)}
            aria-label="Date range preset"
            className="bg-transparent font-medium text-foreground focus:outline-none"
          >
            <option value="all" className="bg-popover text-popover-foreground">
              All Available Dates
            </option>
            <option value="30d" className="bg-popover text-popover-foreground">
              Last 30 Days
            </option>
            <option value="90d" className="bg-popover text-popover-foreground">
              Last 90 Days
            </option>
            <option value="12m" className="bg-popover text-popover-foreground">
              Last 12 Months
            </option>
            <option value="ytd" className="bg-popover text-popover-foreground">
              Year to Date
            </option>
            <option value="custom" className="bg-popover text-popover-foreground">
              Custom Range
            </option>
          </select>
        </div>

        {/* Custom Start/End Inputs */}
        <div className="flex flex-wrap items-center gap-2 text-xs">
          <input
            type="date"
            value={startDate}
            onChange={(e) => onStartDateChange(e.target.value)}
            aria-label="Start date"
            className="h-8 rounded-lg border border-border bg-background/60 px-2.5 text-xs text-foreground"
          />
          <span className="text-muted-foreground">to</span>
          <input
            type="date"
            value={endDate}
            onChange={(e) => onEndDateChange(e.target.value)}
            aria-label="End date"
            className="h-8 rounded-lg border border-border bg-background/60 px-2.5 text-xs text-foreground"
          />
        </div>
      </div>

      <div className="flex items-center justify-between gap-3 lg:justify-end">
        {filteredRows !== undefined && totalRows !== undefined && (
          <span className="text-[11px] text-muted-foreground tabular-nums">
            Showing <strong className="text-foreground">{filteredRows}</strong> of{" "}
            {totalRows} rows
          </span>
        )}
        <Button type="button" variant="ghost" size="sm" onClick={onReset}>
          <RotateCcw className="h-3.5 w-3.5" />
          Reset
        </Button>
      </div>
    </div>
  );
}
