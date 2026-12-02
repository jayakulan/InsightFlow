import {
  AlertTriangle,
  BarChart3,
  Bot,
  FileSpreadsheet,
  FileText,
  Sparkles,
  TrendingUp,
} from "lucide-react";

export function FeaturesGridSection() {
  return (
    <section id="features" className="mx-auto max-w-6xl px-4 py-16 sm:px-6">
      <div className="mx-auto max-w-2xl text-center">
        <p className="text-[11px] font-semibold uppercase tracking-widest text-primary">
          Core Capabilities
        </p>
        <h2 className="mt-2.5 text-2xl font-semibold tracking-tight text-foreground sm:text-4xl">
          Everything You Need. One Intelligent Platform.
        </h2>
        <p className="mt-3 text-sm text-muted-foreground">
          Purpose-built AI architecture engineered for business clarity, accuracy,
          and speed.
        </p>
      </div>

      <div className="mt-12 grid gap-5 md:grid-cols-2 lg:grid-cols-3">
        {/* 1. AI Data Analyst */}
        <div className="flex flex-col justify-between rounded-2xl border border-border/80 bg-card/70 p-6 transition-colors hover:border-primary/40">
          <div>
            <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-violet-500/15 text-violet-400">
              <Bot className="h-5 w-5" />
            </div>
            <h3 className="mt-4 text-base font-semibold text-foreground">
              AI Data Analyst
            </h3>
            <p className="mt-2 text-xs leading-relaxed text-muted-foreground">
              Ask questions in natural language and get verified metrics, period
              comparisons, and chart insights grounded in your dataset.
            </p>
          </div>
          <div className="mt-5 flex items-center gap-2 rounded-lg border border-border/70 bg-background/70 px-3 py-2 text-[11px] text-muted-foreground">
            <Sparkles className="h-3.5 w-3.5 shrink-0 text-violet-400" />
            <span className="truncate">&ldquo;Why did Q4 margin dip?&rdquo;</span>
          </div>
        </div>

        {/* 2. Interactive Analytics */}
        <div className="flex flex-col justify-between rounded-2xl border border-border/80 bg-card/70 p-6 transition-colors hover:border-primary/40">
          <div>
            <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-blue-500/15 text-blue-400">
              <BarChart3 className="h-5 w-5" />
            </div>
            <h3 className="mt-4 text-base font-semibold text-foreground">
              Interactive Analytics
            </h3>
            <p className="mt-2 text-xs leading-relaxed text-muted-foreground">
              Explore revenue, profit, category mix, and regional performance
              through responsive Apache ECharts dashboards.
            </p>
          </div>
          <div className="mt-5 flex h-10 items-end justify-between gap-2 rounded-lg border border-border/70 bg-background/70 px-4 py-2">
            <span className="h-3 w-3 rounded-t bg-blue-500/50" />
            <span className="h-5 w-3 rounded-t bg-blue-500/70" />
            <span className="h-4 w-3 rounded-t bg-cyan-500/70" />
            <span className="h-7 w-3 rounded-t bg-cyan-400" />
            <span className="h-6 w-3 rounded-t bg-violet-400" />
          </div>
        </div>

        {/* 3. Smart Data Upload */}
        <div className="flex flex-col justify-between rounded-2xl border border-border/80 bg-card/70 p-6 transition-colors hover:border-primary/40">
          <div>
            <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-cyan-500/15 text-cyan-400">
              <FileSpreadsheet className="h-5 w-5" />
            </div>
            <h3 className="mt-4 text-base font-semibold text-foreground">
              Smart Data Upload
            </h3>
            <p className="mt-2 text-xs leading-relaxed text-muted-foreground">
              Upload CSV or Excel files with automatic column classification,
              missing-value checks, and duplicate detection.
            </p>
          </div>
          <div className="mt-5 flex items-center justify-between rounded-lg border border-border/70 bg-background/70 px-3 py-2 text-[11px]">
            <span className="truncate font-mono text-muted-foreground">
              sales_2026.xlsx
            </span>
            <span className="font-medium text-emerald-400">99.8% Ready</span>
          </div>
        </div>

        {/* 4. Anomaly Detection */}
        <div className="flex flex-col justify-between rounded-2xl border border-border/80 bg-card/70 p-6 transition-colors hover:border-primary/40">
          <div>
            <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-rose-500/15 text-rose-400">
              <AlertTriangle className="h-5 w-5" />
            </div>
            <h3 className="mt-4 text-base font-semibold text-foreground">
              Anomaly Detection
            </h3>
            <p className="mt-2 text-xs leading-relaxed text-muted-foreground">
              Automatically surface unusual revenue drops, order spikes, and
              regional outliers with Z-score and ML baselines.
            </p>
          </div>
          <div className="mt-5 flex items-center gap-2 rounded-lg border border-rose-500/30 bg-rose-500/10 px-3 py-2 text-[11px] text-rose-400">
            <AlertTriangle className="h-3.5 w-3.5 shrink-0" />
            <span className="truncate">Spike detected in APAC region</span>
          </div>
        </div>

        {/* 5. Predictive Forecasting */}
        <div className="flex flex-col justify-between rounded-2xl border border-border/80 bg-card/70 p-6 transition-colors hover:border-primary/40">
          <div>
            <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-indigo-500/15 text-indigo-400">
              <TrendingUp className="h-5 w-5" />
            </div>
            <h3 className="mt-4 text-base font-semibold text-foreground">
              Predictive Forecasting
            </h3>
            <p className="mt-2 text-xs leading-relaxed text-muted-foreground">
              Project revenue and order trends with confidence intervals and
              chronological validation accuracy metrics.
            </p>
          </div>
          <div className="mt-5 flex items-center justify-between rounded-lg border border-border/70 bg-background/70 px-3 py-2 text-[11px]">
            <span className="text-muted-foreground">Horizon: +3 Months</span>
            <span className="font-medium text-indigo-400">Confidence Bands</span>
          </div>
        </div>

        {/* 6. AI Business Reports */}
        <div className="flex flex-col justify-between rounded-2xl border border-border/80 bg-card/70 p-6 transition-colors hover:border-primary/40">
          <div>
            <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-emerald-500/15 text-emerald-400">
              <FileText className="h-5 w-5" />
            </div>
            <h3 className="mt-4 text-base font-semibold text-foreground">
              AI Business Reports
            </h3>
            <p className="mt-2 text-xs leading-relaxed text-muted-foreground">
              Generate executive summaries, KPI breakdowns, and strategic
              recommendations with PDF and Excel export.
            </p>
          </div>
          <div className="mt-5 flex items-center justify-between rounded-lg border border-border/70 bg-background/70 px-3 py-2 text-[11px]">
            <span className="truncate text-muted-foreground">
              Executive_Q4.pdf
            </span>
            <span className="font-medium text-cyan-400">Export Ready</span>
          </div>
        </div>
      </div>
    </section>
  );
}
