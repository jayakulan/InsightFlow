"use client";

import { useState } from "react";
import {
  AlertTriangle,
  Bot,
  Check,
  ChevronDown,
  ChevronUp,
  Copy,
  Database,
  Sparkles,
} from "lucide-react";
import type { ChatMessage } from "@/types/api";
import { DynamicAiChart } from "@/components/ai-analyst/dynamic-ai-chart";
import { Badge } from "@/components/ui/badge";

interface AiResponseCardProps {
  message: ChatMessage;
  onSelectFollowUp: (question: string) => void;
}

export function AiResponseCard({
  message,
  onSelectFollowUp,
}: AiResponseCardProps) {
  const [copied, setCopied] = useState(false);
  const [showEvidence, setShowEvidence] = useState(false);

  const structured = message.structured;

  const handleCopy = async () => {
    const text = [
      message.content,
      ...(structured?.keyFindings ?? []).map((f) => `• ${f}`),
    ].join("\n");
    await navigator.clipboard.writeText(text);
    setCopied(true);
    setTimeout(() => setCopied(false), 1800);
  };

  return (
    <div className="flex items-start gap-3">
      <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-gradient-to-br from-violet-500 to-blue-500 text-white shadow-sm">
        <Bot className="h-4 w-4" />
      </div>

      <div className="min-w-0 flex-1 space-y-3 rounded-2xl rounded-tl-sm border border-border bg-card p-4 sm:p-5">
        <div className="flex items-center justify-between gap-2">
          <div className="flex items-center gap-2">
            <span className="inline-flex items-center gap-1 text-[11px] font-semibold uppercase tracking-wider text-primary">
              <Sparkles className="h-3 w-3" />
              AI Data Analyst
            </span>
            {structured && structured.evidence.length > 0 && (
              <Badge variant="success">
                {structured.evidence.length} tool
                {structured.evidence.length > 1 ? "s" : ""} verified
              </Badge>
            )}
          </div>
          <button
            type="button"
            onClick={handleCopy}
            className="inline-flex items-center gap-1 rounded-md px-2 py-1 text-[11px] text-muted-foreground transition-colors hover:bg-secondary hover:text-foreground"
          >
            {copied ? (
              <>
                <Check className="h-3 w-3 text-emerald-500" />
                Copied
              </>
            ) : (
              <>
                <Copy className="h-3 w-3" />
                Copy
              </>
            )}
          </button>
        </div>

        {/* Main Answer */}
        <p className="whitespace-pre-line text-xs leading-relaxed text-foreground/95 sm:text-sm">
          {message.content}
        </p>

        {/* Missing Data Notice */}
        {structured?.missingDataNote && (
          <div className="flex items-start gap-2 rounded-lg border border-amber-500/30 bg-amber-500/10 px-3 py-2 text-xs text-amber-500 dark:text-amber-400">
            <AlertTriangle className="mt-0.5 h-3.5 w-3.5 shrink-0" />
            <span>{structured.missingDataNote}</span>
          </div>
        )}

        {/* Key Findings */}
        {structured && structured.keyFindings.length > 0 && (
          <div className="space-y-1.5 rounded-xl border border-border/70 bg-background/50 p-3.5">
            <p className="text-[10px] font-semibold uppercase tracking-wider text-muted-foreground">
              Key Findings
            </p>
            <ul className="space-y-1 text-xs text-foreground/90">
              {structured.keyFindings.map((finding, idx) => (
                <li key={idx} className="flex items-start gap-2">
                  <span className="mt-1.5 h-1.5 w-1.5 shrink-0 rounded-full bg-primary" />
                  <span>{finding}</span>
                </li>
              ))}
            </ul>
          </div>
        )}

        {/* Inline ECharts */}
        {structured?.chart && <DynamicAiChart config={structured.chart} />}

        {/* Tool Execution Evidence Accordion */}
        {structured && structured.evidence.length > 0 && (
          <div className="border-t border-border/70 pt-3">
            <button
              type="button"
              onClick={() => setShowEvidence((prev) => !prev)}
              className="inline-flex items-center gap-1.5 text-[11px] font-medium text-muted-foreground hover:text-foreground"
            >
              <Database className="h-3.5 w-3.5 text-primary" />
              Source Data &amp; Calculation Evidence ({structured.evidence.length})
              {showEvidence ? (
                <ChevronUp className="h-3.5 w-3.5" />
              ) : (
                <ChevronDown className="h-3.5 w-3.5" />
              )}
            </button>

            {showEvidence && (
              <div className="mt-2.5 space-y-2">
                {structured.evidence.map((ev, idx) => (
                  <div
                    key={idx}
                    className="rounded-lg border border-border/70 bg-background/70 p-2.5 text-[11px]"
                  >
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-mono font-semibold text-primary">
                        {ev.toolName}
                      </span>
                      <span className="truncate font-mono text-[10px] text-muted-foreground">
                        args: {ev.argumentsJson}
                      </span>
                    </div>
                    <pre className="mt-1.5 max-h-36 overflow-auto whitespace-pre-wrap break-all font-mono text-[10px] text-muted-foreground">
                      {ev.resultJson}
                    </pre>
                  </div>
                ))}
              </div>
            )}
          </div>
        )}

        {/* Follow-up Suggestions */}
        {structured && structured.followUpQuestions.length > 0 && (
          <div className="flex flex-wrap gap-1.5 pt-1">
            {structured.followUpQuestions.map((q) => (
              <button
                key={q}
                type="button"
                onClick={() => onSelectFollowUp(q)}
                className="rounded-lg border border-border bg-background/60 px-2.5 py-1 text-[11px] text-muted-foreground transition-colors hover:border-primary/40 hover:text-foreground"
              >
                {q}
              </button>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
