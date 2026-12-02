import { apiRequest } from "@/lib/api/client";
import type {
  DatasetDetail,
  DatasetPreview,
  DatasetQualityReport,
  DatasetSummary,
  UpdateColumnMappingItem,
} from "@/types/api";

export const datasetService = {
  getAll: (workspaceId: string) =>
    apiRequest<DatasetSummary[]>(`/datasets?workspaceId=${encodeURIComponent(workspaceId)}`),

  upload: (workspaceId: string, file: File, name?: string) => {
    const formData = new FormData();
    formData.append("file", file);
    formData.append("workspaceId", workspaceId);
    if (name?.trim()) {
      formData.append("name", name.trim());
    }
    return apiRequest<DatasetDetail>("/datasets/upload", {
      method: "POST",
      body: formData,
    });
  },

  getById: (id: string, workspaceId: string) =>
    apiRequest<DatasetDetail>(`/datasets/${id}?workspaceId=${encodeURIComponent(workspaceId)}`),

  getPreview: (id: string, workspaceId: string, page = 1, pageSize = 25) =>
    apiRequest<DatasetPreview>(
      `/datasets/${id}/preview?workspaceId=${encodeURIComponent(workspaceId)}&page=${page}&pageSize=${pageSize}`
    ),

  getQualityReport: (id: string, workspaceId: string) =>
    apiRequest<DatasetQualityReport>(
      `/datasets/${id}/quality?workspaceId=${encodeURIComponent(workspaceId)}`
    ),

  updateColumns: (id: string, workspaceId: string, columns: UpdateColumnMappingItem[]) =>
    apiRequest<DatasetDetail>(
      `/datasets/${id}/columns?workspaceId=${encodeURIComponent(workspaceId)}`,
      {
        method: "PUT",
        body: { columns },
      }
    ),

  confirmImport: (id: string, workspaceId: string, removeDuplicates = false) =>
    apiRequest<DatasetDetail>(
      `/datasets/${id}/import?workspaceId=${encodeURIComponent(workspaceId)}`,
      {
        method: "POST",
        body: { removeDuplicates },
      }
    ),

  delete: (id: string, workspaceId: string) =>
    apiRequest<void>(`/datasets/${id}?workspaceId=${encodeURIComponent(workspaceId)}`, {
      method: "DELETE",
    }),
};
