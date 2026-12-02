import { apiRequest } from "@/lib/api/client";
import type {
  AiChatResponse,
  ChatSessionDetail,
  ChatSessionSummary,
} from "@/types/api";

export interface AiChatPayload {
  workspaceId: string;
  datasetId: string;
  sessionId?: string | null;
  question: string;
}

export const aiService = {
  chat: (payload: AiChatPayload) =>
    apiRequest<AiChatResponse>("/ai/chat", {
      method: "POST",
      body: payload,
    }),

  getSessions: (workspaceId: string) =>
    apiRequest<ChatSessionSummary[]>(
      `/ai/sessions?workspaceId=${encodeURIComponent(workspaceId)}`
    ),

  getSession: (sessionId: string, workspaceId: string) =>
    apiRequest<ChatSessionDetail>(
      `/ai/sessions/${sessionId}?workspaceId=${encodeURIComponent(workspaceId)}`
    ),

  deleteSession: (sessionId: string, workspaceId: string) =>
    apiRequest<void>(
      `/ai/sessions/${sessionId}?workspaceId=${encodeURIComponent(workspaceId)}`,
      { method: "DELETE" }
    ),
};
