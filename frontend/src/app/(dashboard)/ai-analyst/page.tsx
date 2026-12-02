"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  AlertCircle,
  Bot,
  Database,
  Loader2,
  MessageSquarePlus,
  Send,
  Sparkles,
  Trash2,
  UploadCloud,
} from "lucide-react";
import { aiService } from "@/services/ai.service";
import { datasetService } from "@/services/dataset.service";
import { ApiError } from "@/lib/api/client";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { cn } from "@/lib/utils";
import type { ChatMessage } from "@/types/api";
import { AiResponseCard } from "@/components/ai-analyst/ai-response-card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";

const SUGGESTED_QUESTIONS = [
  "What are the total revenue, profit, orders, and profit margin in this dataset?",
  "Show monthly revenue and profit trends over time as an area chart.",
  "Show sales by region and highlight the top-performing region.",
  "Which products generated the highest revenue and profit?",
  "Show sales by category as a donut chart.",
  "Compare Q1 2025 vs Q4 2025 revenue and profit performance.",
];

export default function AiAnalystPage() {
  const queryClient = useQueryClient();
  const { workspaces, activeWorkspaceId } = useWorkspaceStore();
  const activeWorkspace =
    workspaces.find((w) => w.id === activeWorkspaceId) ?? workspaces[0];
  const workspaceId = activeWorkspace?.id ?? "";

  const [selectedDatasetId, setSelectedDatasetId] = useState<string>("");
  const [activeSessionId, setActiveSessionId] = useState<string | null>(null);
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [input, setInput] = useState("");
  const [chatError, setChatError] = useState<string | null>(null);

  const bottomRef = useRef<HTMLDivElement | null>(null);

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

  const activeDataset = importedDatasets.find((d) => d.id === activeDatasetId);

  const { data: sessions, isLoading: sessionsLoading } = useQuery({
    queryKey: ["ai-sessions", workspaceId],
    queryFn: () => aiService.getSessions(workspaceId),
    enabled: Boolean(workspaceId),
  });

  const loadSessionMutation = useMutation({
    mutationFn: (sessionId: string) => aiService.getSession(sessionId, workspaceId),
    onSuccess: (detail) => {
      setActiveSessionId(detail.id);
      setSelectedDatasetId(detail.datasetId);
      setMessages(detail.messages);
      setChatError(null);
    },
  });

  const deleteSessionMutation = useMutation({
    mutationFn: (sessionId: string) =>
      aiService.deleteSession(sessionId, workspaceId),
    onSuccess: (_, deletedId) => {
      queryClient.invalidateQueries({ queryKey: ["ai-sessions", workspaceId] });
      if (activeSessionId === deletedId) {
        setActiveSessionId(null);
        setMessages([]);
      }
    },
  });

  const askMutation = useMutation({
    mutationFn: (question: string) =>
      aiService.chat({
        workspaceId,
        datasetId: activeDatasetId,
        sessionId: activeSessionId,
        question,
      }),
    onMutate: (question) => {
      setChatError(null);
      const optimisticUser: ChatMessage = {
        id: `temp-${Date.now()}`,
        role: "user",
        content: question,
        structured: null,
        createdAtUtc: new Date().toISOString(),
      };
      setMessages((prev) => [...prev, optimisticUser]);
    },
    onSuccess: (res) => {
      setActiveSessionId(res.sessionId);
      setMessages((prev) => [
        ...prev.filter((m) => !m.id.startsWith("temp-")),
        res.userMessage,
        res.assistantMessage,
      ]);
      queryClient.invalidateQueries({ queryKey: ["ai-sessions", workspaceId] });
    },
    onError: (err) => {
      setMessages((prev) => prev.filter((m) => !m.id.startsWith("temp-")));
      setChatError(
        err instanceof ApiError
          ? err.message
          : "Failed to get a response from the AI Data Analyst."
      );
    },
  });

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages, askMutation.isPending]);

  const handleSend = (questionText?: string) => {
    const text = (questionText ?? input).trim();
    if (!text || !activeDatasetId || askMutation.isPending) return;
    if (!questionText) {
      setInput("");
    }
    askMutation.mutate(text);
  };

  const handleNewChat = () => {
    setActiveSessionId(null);
    setMessages([]);
    setChatError(null);
  };

  if (datasetsLoading) {
    return (
      <div className="grid gap-4 lg:grid-cols-12">
        <Skeleton className="h-[600px] rounded-xl lg:col-span-3" />
        <Skeleton className="h-[600px] rounded-xl lg:col-span-9" />
      </div>
    );
  }

  if (importedDatasets.length === 0) {
    return (
      <Card className="mx-auto max-w-2xl border-dashed">
        <CardContent className="flex flex-col items-center px-6 py-14 text-center">
          <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-primary/15 text-primary">
            <Bot className="h-6 w-6" />
          </div>
          <h2 className="mt-4 font-display text-lg font-semibold text-foreground">
            Import a Dataset to Ask AI Questions
          </h2>
          <p className="mt-2 max-w-md text-xs leading-relaxed text-muted-foreground">
            The AI Data Analyst grounds every answer and chart in verified metrics
            from your imported PostgreSQL datasets. Upload and confirm a dataset first.
          </p>
          <Link href="/datasets" className="mt-6">
            <Button>
              <UploadCloud className="h-4 w-4" />
              Go to Datasets
            </Button>
          </Link>
        </CardContent>
      </Card>
    );
  }

  return (
    <div className="grid gap-4 lg:grid-cols-12">
      {/* Left Conversation History Sidebar */}
      <aside className="flex flex-col rounded-xl border border-border bg-card lg:col-span-3 lg:h-[calc(100vh-8.5rem)]">
        <div className="flex items-center justify-between border-b border-border p-3.5">
          <span className="text-xs font-semibold text-foreground">
            Conversations
          </span>
          <Button
            type="button"
            size="sm"
            variant="outline"
            onClick={handleNewChat}
            className="h-7 px-2.5 text-[11px]"
          >
            <MessageSquarePlus className="h-3.5 w-3.5" />
            New Chat
          </Button>
        </div>

        <div className="flex-1 space-y-1 overflow-y-auto p-2.5">
          {sessionsLoading ? (
            <div className="space-y-2 p-1">
              <Skeleton className="h-12 w-full" />
              <Skeleton className="h-12 w-full" />
            </div>
          ) : !sessions || sessions.length === 0 ? (
            <p className="px-2 py-6 text-center text-[11px] text-muted-foreground">
              No past conversations yet. Ask a question to start.
            </p>
          ) : (
            sessions.map((s) => {
              const isActive = s.id === activeSessionId;
              return (
                <div
                  key={s.id}
                  className={cn(
                    "group flex items-center justify-between gap-2 rounded-lg px-2.5 py-2 text-xs transition-colors",
                    isActive
                      ? "bg-primary/15 text-primary"
                      : "text-foreground/90 hover:bg-secondary/60"
                  )}
                >
                  <button
                    type="button"
                    onClick={() => loadSessionMutation.mutate(s.id)}
                    className="min-w-0 flex-1 text-left"
                  >
                    <p className="truncate font-medium">{s.title}</p>
                    <p className="mt-0.5 truncate text-[10px] text-muted-foreground">
                      {s.datasetName}
                    </p>
                  </button>
                  <button
                    type="button"
                    onClick={() => deleteSessionMutation.mutate(s.id)}
                    aria-label="Delete conversation"
                    className="rounded p-1 text-muted-foreground opacity-0 transition-opacity hover:text-destructive group-hover:opacity-100"
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                  </button>
                </div>
              );
            })
          )}
        </div>
      </aside>

      {/* Main Chat Area */}
      <section className="flex flex-col overflow-hidden rounded-xl border border-border bg-card lg:col-span-9 lg:h-[calc(100vh-8.5rem)]">
        {/* Chat Top Context Bar */}
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-border bg-muted/20 px-4 py-3">
          <div className="flex flex-wrap items-center gap-2.5">
            <div className="flex items-center gap-2 rounded-lg border border-border bg-background/70 px-3 py-1.5 text-xs">
              <Database className="h-3.5 w-3.5 text-primary" />
              <span className="text-muted-foreground">Dataset:</span>
              <select
                value={activeDatasetId}
                onChange={(e) => {
                  setSelectedDatasetId(e.target.value);
                  handleNewChat();
                }}
                aria-label="Select dataset for AI analysis"
                className="bg-transparent font-medium text-foreground focus:outline-none"
              >
                {importedDatasets.map((ds) => (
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
            {activeDataset && (
              <Badge variant="secondary">
                {activeDataset.columnCount} cols · {activeDataset.qualityScore.toFixed(1)}% quality
              </Badge>
            )}
          </div>

          {messages.length > 0 && (
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={handleNewChat}
              className="text-xs"
            >
              Clear Conversation
            </Button>
          )}
        </div>

        {/* Message Feed */}
        <div className="flex-1 space-y-5 overflow-y-auto p-4 sm:p-6">
          {messages.length === 0 ? (
            <div className="mx-auto max-w-2xl py-6 text-center">
              <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-2xl bg-gradient-to-br from-violet-500 to-blue-500 text-white shadow-md shadow-violet-500/20">
                <Sparkles className="h-6 w-6" />
              </div>
              <h2 className="mt-4 font-display text-xl font-semibold text-foreground">
                Ask Anything About {activeDataset?.name}
              </h2>
              <p className="mt-1.5 text-xs text-muted-foreground">
                InsightFlow AI executes verified analytics tools against your dataset
                and builds interactive ECharts visualizations—never guessing numbers.
              </p>

              <div className="mt-6 grid gap-2.5 text-left sm:grid-cols-2">
                {SUGGESTED_QUESTIONS.map((q) => (
                  <button
                    key={q}
                    type="button"
                    onClick={() => handleSend(q)}
                    className="rounded-xl border border-border bg-background/60 p-3.5 text-xs text-foreground/90 transition-colors hover:border-primary/50 hover:bg-primary/5"
                  >
                    {q}
                  </button>
                ))}
              </div>
            </div>
          ) : (
            messages.map((msg) =>
              msg.role === "user" ? (
                <div key={msg.id} className="flex justify-end">
                  <div className="max-w-xl rounded-2xl rounded-br-sm border border-primary/30 bg-primary/15 px-4 py-2.5 text-xs font-medium text-foreground sm:text-sm">
                    {msg.content}
                  </div>
                </div>
              ) : (
                <AiResponseCard
                  key={msg.id}
                  message={msg}
                  onSelectFollowUp={(q) => handleSend(q)}
                />
              )
            )
          )}

          {askMutation.isPending && (
            <div className="flex items-center gap-3">
              <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-gradient-to-br from-violet-500 to-blue-500 text-white">
                <Loader2 className="h-4 w-4 animate-spin" />
              </div>
              <div className="rounded-xl border border-border bg-background/70 px-4 py-2.5 text-xs text-muted-foreground">
                Running analytics tools on {activeDataset?.name}...
              </div>
            </div>
          )}

          {chatError && (
            <div className="flex items-start gap-2 rounded-xl border border-destructive/40 bg-destructive/10 px-4 py-3 text-xs text-destructive">
              <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" />
              <span>{chatError}</span>
            </div>
          )}

          <div ref={bottomRef} />
        </div>

        {/* Bottom Prompt Bar */}
        <form
          onSubmit={(e) => {
            e.preventDefault();
            handleSend();
          }}
          className="border-t border-border bg-background/50 p-3 sm:p-4"
        >
          <div className="flex items-end gap-2.5">
            <textarea
              rows={1}
              value={input}
              onChange={(e) => setInput(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === "Enter" && !e.shiftKey) {
                  e.preventDefault();
                  handleSend();
                }
              }}
              placeholder="Ask a business question or request a chart (e.g., 'Show sales by region')..."
              disabled={askMutation.isPending}
              className="max-h-32 min-h-[42px] flex-1 resize-none rounded-xl border border-input bg-card px-3.5 py-2.5 text-xs text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring sm:text-sm"
            />
            <Button
              type="submit"
              disabled={!input.trim() || askMutation.isPending}
              className="h-[42px] px-4"
            >
              {askMutation.isPending ? (
                <Loader2 className="h-4 w-4 animate-spin" />
              ) : (
                <>
                  <Send className="h-4 w-4" />
                  <span className="hidden sm:inline">Ask AI</span>
                </>
              )}
            </Button>
          </div>
        </form>
      </section>
    </div>
  );
}
