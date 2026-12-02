"use client";

import { useState } from "react";
import { Bot, CheckCircle2, Sparkles } from "lucide-react";
import { cn } from "@/lib/utils";

interface PromptScenario {
  id: string;
  question: string;
  summary: string;
  highlightMetric: string;
  highlightDetail: string;
  chartTitle: string;
  bars: { label: string; delta: string; width: string; tone: "rose" | "emerald" | "cyan" | "violet" }[];
}

const SCENARIOS: PromptScenario[] = [
  {
    id: "rev-drop",
    question: "Why did revenue drop in North America last month?",
    summary: "Revenue in North America declined by",
    highlightMetric: "14.2%",
    highlightDetail:
      "compared to the previous month. The primary driver was a drop of 210 orders in Electronics, partially offset by Home Office growth.",
    chartTitle: "Category Impact (MoM)",
    bars: [
      { label: "Electronics", delta: "-14.2%", width: "78%", tone: "rose" },
      { label: "Home Office", delta: "+6.3%", width: "56%", tone: "emerald" },
      { label: "Accessories", delta: "+2.1%", width: "38%", tone: "cyan" },
    ],
  },
  {
    id: "region-sales",
    question: "Show sales by region this quarter.",
    summary: "Total quarterly revenue reached",
    highlightMetric: "$542,800",
    highlightDetail:
      "across four regions. North America generated 43.5% of total volume, while Europe posted the fastest quarter-over-quarter expansion.",
    chartTitle: "Quarterly Revenue Share",
    bars: [
      { label: "North America", delta: "$236.1k", width: "88%", tone: "violet" },
      { label: "Europe", delta: "$154.4k", width: "62%", tone: "cyan" },
      { label: "Asia Pacific", delta: "$102.8k", width: "44%", tone: "emerald" },
    ],
  },
  {
    id: "top-anomalies",
    question: "What are the most unusual trends?",
    summary: "Detected a significant order spike of",
    highlightMetric: "+34.8%",
    highlightDetail:
      "in Asia Pacific during Week 3 (Z-score 2.9), driven by enterprise bulk purchases of ProBook Ultra 15.",
    chartTitle: "Anomaly Deviation Score",
    bars: [
      { label: "APAC · Week 3", delta: "+34.8%", width: "84%", tone: "emerald" },
      { label: "NA · Freight Cost", delta: "+11.4%", width: "52%", tone: "rose" },
      { label: "EU · Accessories", delta: "+8.9%", width: "41%", tone: "cyan" },
    ],
  },
];

const BAR_TONE_CLASS = {
  rose: "bg-gradient-to-r from-rose-500 to-orange-400",
  emerald: "bg-gradient-to-r from-emerald-500 to-teal-400",
  cyan: "bg-gradient-to-r from-blue-500 to-cyan-400",
  violet: "bg-gradient-to-r from-violet-500 to-indigo-400",
};

const TEXT_TONE_CLASS = {
  rose: "text-rose-400",
  emerald: "text-emerald-400",
  cyan: "text-cyan-400",
  violet: "text-violet-400",
};

export function AiAnalystShowcase() {
  const [selectedId, setSelectedId] = useState<string>(SCENARIOS[0].id);
  const active = SCENARIOS.find((s) => s.id === selectedId) ?? SCENARIOS[0];

  return (
    <section id="ai-analyst" className="mx-auto max-w-5xl px-4 py-16 sm:px-6">
      <div className="mx-auto max-w-2xl text-center">
        <p className="text-[11px] font-semibold uppercase tracking-widest text-cyan-400">
          Conversational Intelligence
        </p>
        <h2 className="mt-2.5 text-2xl font-semibold tracking-tight text-foreground sm:text-4xl">
          Just Ask. Your Data Has the Answer.
        </h2>
        <p className="mt-3 text-sm text-muted-foreground">
          Skip manual SQL and complex pivot tables. Ask a question in plain
          English and receive tool-verified answers with inline visualizations.
        </p>
      </div>

      <div className="mt-10 overflow-hidden rounded-2xl border border-border/80 bg-card/85 shadow-xl backdrop-blur-md">
        {/* Chat Card Header */}
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-border/70 bg-muted/30 px-5 py-3.5">
          <div className="flex items-center gap-2.5">
            <div className="flex h-7 w-7 items-center justify-center rounded-lg bg-gradient-to-br from-violet-500 to-blue-500 text-white">
              <Bot className="h-4 w-4" />
            </div>
            <div>
              <p className="text-xs font-semibold text-foreground">
                InsightFlow AI Analyst
              </p>
              <p className="text-[10px] text-muted-foreground">
                Dataset: Retail_Sales_2026.csv
              </p>
            </div>
          </div>
          <span className="inline-flex items-center gap-1.5 rounded-full border border-emerald-500/30 bg-emerald-500/10 px-2.5 py-0.5 text-[10px] font-medium text-emerald-400">
            <CheckCircle2 className="h-3 w-3" />
            Verified Calculations
          </span>
        </div>

        {/* Conversation Body */}
        <div className="space-y-5 p-5 sm:p-6">
          {/* User Prompt Bubble */}
          <div className="flex justify-end">
            <div className="max-w-md rounded-2xl rounded-br-sm border border-violet-500/30 bg-violet-600/20 px-4 py-2.5 text-xs font-medium text-foreground">
              {active.question}
            </div>
          </div>

          {/* AI Response Card */}
          <div className="rounded-xl border border-border/70 bg-background/70 p-4 sm:p-5">
            <div className="flex items-center gap-1.5 text-[10px] font-semibold uppercase tracking-wider text-primary">
              <Sparkles className="h-3.5 w-3.5" />
              AI Analysis
            </div>
            <p className="mt-2.5 text-xs leading-relaxed text-foreground/90 sm:text-sm">
              {active.summary}{" "}
              <span className="font-semibold text-cyan-400">
                {active.highlightMetric}
              </span>{" "}
              {active.highlightDetail}
            </p>

            {/* Inline Chart Breakdown */}
            <div className="mt-4 rounded-xl border border-border/60 bg-card/60 p-4">
              <p className="mb-3 text-[10px] font-semibold uppercase tracking-wider text-muted-foreground">
                {active.chartTitle}
              </p>
              <div className="space-y-2.5">
                {active.bars.map((bar) => (
                  <div key={bar.label} className="space-y-1">
                    <div className="flex items-center justify-between text-xs">
                      <span className="text-foreground/90">{bar.label}</span>
                      <span className={`font-semibold ${TEXT_TONE_CLASS[bar.tone]}`}>
                        {bar.delta}
                      </span>
                    </div>
                    <div className="h-1.5 w-full overflow-hidden rounded-full bg-secondary">
                      <div
                        className={`h-full rounded-full transition-all duration-300 ${BAR_TONE_CLASS[bar.tone]}`}
                        style={{ width: bar.width }}
                      />
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </div>

          {/* Try Asking Suggestions */}
          <div className="border-t border-border/60 pt-4">
            <p className="mb-2.5 text-[10px] font-semibold uppercase tracking-wider text-muted-foreground">
              Try asking
            </p>
            <div className="flex flex-wrap gap-2">
              {SCENARIOS.map((scenario) => {
                const isSelected = scenario.id === active.id;
                return (
                  <button
                    key={scenario.id}
                    type="button"
                    onClick={() => setSelectedId(scenario.id)}
                    className={cn(
                      "rounded-lg border px-3 py-1.5 text-left text-xs transition-colors",
                      isSelected
                        ? "border-primary/50 bg-primary/15 text-foreground"
                        : "border-border bg-background/60 text-muted-foreground hover:border-primary/30 hover:text-foreground"
                    )}
                  >
                    &ldquo;{scenario.question}&rdquo;
                  </button>
                );
              })}
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
