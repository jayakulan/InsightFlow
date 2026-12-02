import type {
  ColumnDataType,
  ColumnSemanticRole,
  DatasetStatus,
  ImportJobStatus,
} from "@/types/api";

export const DATASET_STATUS_META: Record<
  DatasetStatus,
  { label: string; variant: "default" | "secondary" | "success" | "warning" | "destructive" }
> = {
  1: { label: "Uploaded", variant: "secondary" },
  2: { label: "Ready to Import", variant: "warning" },
  3: { label: "Imported", variant: "success" },
  4: { label: "Failed", variant: "destructive" },
};

export const IMPORT_JOB_STATUS_META: Record<
  ImportJobStatus,
  { label: string; variant: "default" | "secondary" | "success" | "warning" | "destructive" }
> = {
  1: { label: "Pending", variant: "warning" },
  2: { label: "Completed", variant: "success" },
  3: { label: "Failed", variant: "destructive" },
};

export const COLUMN_TYPE_OPTIONS: { value: ColumnDataType; label: string }[] = [
  { value: 1, label: "Date" },
  { value: 2, label: "Numeric" },
  { value: 3, label: "Categorical" },
  { value: 4, label: "Identifier" },
  { value: 5, label: "Boolean" },
  { value: 6, label: "Text" },
];

export const SEMANTIC_ROLE_OPTIONS: { value: ColumnSemanticRole; label: string }[] = [
  { value: 0, label: "Unmapped" },
  { value: 1, label: "Order ID" },
  { value: 2, label: "Order Date" },
  { value: 3, label: "Product" },
  { value: 4, label: "Category" },
  { value: 5, label: "Region" },
  { value: 6, label: "Customer" },
  { value: 7, label: "Quantity" },
  { value: 8, label: "Unit Price" },
  { value: 9, label: "Revenue" },
  { value: 10, label: "Cost" },
  { value: 11, label: "Profit" },
];

export function getColumnTypeLabel(type: ColumnDataType): string {
  return COLUMN_TYPE_OPTIONS.find((o) => o.value === type)?.label ?? "Text";
}

export function getSemanticRoleLabel(role: ColumnSemanticRole): string {
  return SEMANTIC_ROLE_OPTIONS.find((o) => o.value === role)?.label ?? "Unmapped";
}

export function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}
