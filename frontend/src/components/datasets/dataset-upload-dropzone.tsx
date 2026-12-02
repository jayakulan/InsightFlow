"use client";

import { useRef, useState } from "react";
import { Download, FileSpreadsheet, Loader2, UploadCloud, X } from "lucide-react";
import { datasetService } from "@/services/dataset.service";
import { ApiError } from "@/lib/api/client";
import { formatBytes } from "@/lib/dataset-utils";
import { cn } from "@/lib/utils";
import type { DatasetDetail } from "@/types/api";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

const MAX_BYTES = 25 * 1024 * 1024;
const ACCEPTED_EXT = [".csv", ".xlsx", ".xls"];

interface DatasetUploadDropzoneProps {
  workspaceId: string;
  onUploaded: (dataset: DatasetDetail) => void;
}

export function DatasetUploadDropzone({
  workspaceId,
  onUploaded,
}: DatasetUploadDropzoneProps) {
  const inputRef = useRef<HTMLInputElement | null>(null);
  const [dragging, setDragging] = useState(false);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [datasetName, setDatasetName] = useState("");
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const validateAndSelect = (file: File) => {
    setError(null);
    const lower = file.name.toLowerCase();
    if (!ACCEPTED_EXT.some((ext) => lower.endsWith(ext))) {
      setError("Unsupported file format. Please upload a .csv, .xlsx, or .xls file.");
      return;
    }
    if (file.size <= 0) {
      setError("Selected file is empty.");
      return;
    }
    if (file.size > MAX_BYTES) {
      setError("File exceeds the 25 MB maximum upload size.");
      return;
    }
    setSelectedFile(file);
    if (!datasetName) {
      setDatasetName(file.name.replace(/\.[^/.]+$/, ""));
    }
  };

  const handleDrop = (e: React.DragEvent<HTMLDivElement>) => {
    e.preventDefault();
    setDragging(false);
    const file = e.dataTransfer.files?.[0];
    if (file) {
      validateAndSelect(file);
    }
  };

  const handleUpload = async () => {
    if (!selectedFile || !workspaceId) return;
    setError(null);
    setUploading(true);
    try {
      const created = await datasetService.upload(
        workspaceId,
        selectedFile,
        datasetName
      );
      setSelectedFile(null);
      setDatasetName("");
      onUploaded(created);
    } catch (err) {
      setError(
        err instanceof ApiError
          ? err.message
          : "Failed to upload and parse dataset. Ensure the backend API is running."
      );
    } finally {
      setUploading(false);
    }
  };

  return (
    <div className="space-y-3">
      <div
        onDragOver={(e) => {
          e.preventDefault();
          setDragging(true);
        }}
        onDragLeave={() => setDragging(false)}
        onDrop={handleDrop}
        onClick={() => !selectedFile && inputRef.current?.click()}
        className={cn(
          "flex flex-col items-center justify-center rounded-xl border-2 border-dashed px-6 py-8 text-center transition-colors",
          dragging
            ? "border-primary bg-primary/10"
            : "border-border bg-background/40 hover:border-primary/50 hover:bg-background/60",
          !selectedFile && "cursor-pointer"
        )}
      >
        <input
          ref={inputRef}
          type="file"
          accept=".csv,.xlsx,.xls"
          className="hidden"
          onChange={(e) => {
            const file = e.target.files?.[0];
            if (file) validateAndSelect(file);
            e.target.value = "";
          }}
        />

        {!selectedFile ? (
          <>
            <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-primary/15 text-primary">
              <UploadCloud className="h-5 w-5" />
            </div>
            <p className="mt-3 text-sm font-medium text-foreground">
              Drag and drop your CSV or Excel file here
            </p>
            <p className="mt-1 text-xs text-muted-foreground">
              Supports .csv, .xlsx, and .xls up to 25 MB · Automatic column &amp; quality analysis
            </p>
            <div
              className="mt-4 flex flex-wrap items-center justify-center gap-2"
              onClick={(e) => e.stopPropagation()}
            >
              <Button
                type="button"
                size="sm"
                variant="outline"
                onClick={() => inputRef.current?.click()}
              >
                Browse Files
              </Button>
              <a
                href="/samples/sample-retail-sales.csv"
                download="sample-retail-sales.csv"
                className="inline-flex h-8 items-center gap-1.5 rounded-md border border-border px-3 text-xs font-medium text-muted-foreground transition-colors hover:bg-secondary/70 hover:text-foreground"
              >
                <Download className="h-3.5 w-3.5" />
                Download Sample Retail CSV
              </a>
            </div>
          </>
        ) : (
          <div
            className="w-full max-w-lg space-y-4 text-left"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="flex items-center justify-between rounded-lg border border-border bg-card px-3.5 py-2.5">
              <div className="flex min-w-0 items-center gap-2.5">
                <FileSpreadsheet className="h-5 w-5 shrink-0 text-primary" />
                <div className="min-w-0">
                  <p className="truncate text-xs font-medium text-foreground">
                    {selectedFile.name}
                  </p>
                  <p className="text-[11px] text-muted-foreground">
                    {formatBytes(selectedFile.size)}
                  </p>
                </div>
              </div>
              <button
                type="button"
                onClick={() => {
                  setSelectedFile(null);
                  setDatasetName("");
                }}
                disabled={uploading}
                className="rounded-md p-1 text-muted-foreground hover:bg-secondary hover:text-foreground"
                aria-label="Remove selected file"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <div className="flex flex-col gap-2.5 sm:flex-row">
              <Input
                value={datasetName}
                onChange={(e) => setDatasetName(e.target.value)}
                placeholder="Dataset name (optional)"
                disabled={uploading}
                className="flex-1"
              />
              <Button
                type="button"
                onClick={handleUpload}
                disabled={uploading}
                className="shrink-0"
              >
                {uploading ? (
                  <>
                    <Loader2 className="h-4 w-4 animate-spin" />
                    Parsing...
                  </>
                ) : (
                  <>
                    <UploadCloud className="h-4 w-4" />
                    Upload &amp; Analyze
                  </>
                )}
              </Button>
            </div>
          </div>
        )}
      </div>

      {error && (
        <div className="rounded-lg border border-destructive/40 bg-destructive/10 px-3.5 py-2.5 text-xs text-destructive">
          {error}
        </div>
      )}
    </div>
  );
}
