import { ArrowDown, CheckCircle2, MessageSquareCode, ShieldCheck, Zap } from "lucide-react";

const VALUE_PILLARS = [
  {
    icon: MessageSquareCode,
    accent: "bg-violet-500/15 text-violet-400",
    title: "No complex queries",
    subtitle: "Just ask, anyone can",
  },
  {
    icon: Zap,
    accent: "bg-blue-500/15 text-blue-400",
    title: "Insights in seconds",
    subtitle: "Instant answers from your data",
  },
  {
    icon: ShieldCheck,
    accent: "bg-emerald-500/15 text-emerald-400",
    title: "Decisions, backed by data",
    subtitle: "Never guess or assume",
  },
];

const TRANSFORMATIONS = [
  {
    challengeTag: "Challenge · Manual Work",
    challengeTitle: "Endless Spreadsheets",
    challengeDesc: "Hours wasted building formulas, cleaning rows, and updating pivot tables.",
    solutionTag: "With InsightFlow",
    solutionDesc: "Automated CSV & Excel ingestion with instant column and data quality checks.",
  },
  {
    challengeTag: "Challenge · Delayed Insights",
    challengeTitle: "Complex Analytics",
    challengeDesc: "Waiting on analysts or writing complex SQL for every ad-hoc business question.",
    solutionTag: "With InsightFlow",
    solutionDesc: "Ask plain-English questions and receive tool-verified metrics and charts.",
  },
  {
    challengeTag: "Challenge · Blind Spots",
    challengeTitle: "Missed Opportunities",
    challengeDesc: "Slow reaction to revenue drops, unusual spikes, and regional shifts.",
    solutionTag: "With InsightFlow",
    solutionDesc: "Automated statistical anomaly detection and forward sales forecasting.",
  },
];

export function ProblemSolutionSection() {
  return (
    <>
      {/* Value Pillars Strip */}
      <section className="mx-auto max-w-5xl px-4 py-16 sm:px-6">
        <p className="text-center text-sm font-semibold text-foreground sm:text-base">
          Everything you need to understand your business data.
        </p>
        <div className="mt-8 grid gap-4 md:grid-cols-3">
          {VALUE_PILLARS.map((item) => {
            const Icon = item.icon;
            return (
              <div
                key={item.title}
                className="flex items-center gap-3.5 rounded-xl border border-border/70 bg-card/70 p-4 transition-colors hover:border-primary/40"
              >
                <div
                  className={`flex h-9 w-9 shrink-0 items-center justify-center rounded-lg ${item.accent}`}
                >
                  <Icon className="h-4 w-4" />
                </div>
                <div>
                  <h3 className="text-xs font-semibold text-foreground">
                    {item.title}
                  </h3>
                  <p className="mt-0.5 text-[11px] text-muted-foreground">
                    {item.subtitle}
                  </p>
                </div>
              </div>
            );
          })}
        </div>
      </section>

      {/* Problem vs Solution Section */}
      <section className="mx-auto max-w-6xl px-4 py-16 sm:px-6">
        <div className="mx-auto max-w-2xl text-center">
          <p className="text-[11px] font-semibold uppercase tracking-widest text-rose-400">
            The Problem We Solve
          </p>
          <h2 className="mt-2.5 text-2xl font-semibold tracking-tight text-foreground sm:text-4xl">
            Your Data Has Answers. It&apos;s Time to Find Them.
          </h2>
          <p className="mt-3 text-sm text-muted-foreground">
            Traditional analytics tools leave you stuck with static charts and
            manual reporting. InsightFlow AI delivers grounded clarity in seconds.
          </p>
        </div>

        <div className="mt-12 grid gap-5 lg:grid-cols-3">
          {TRANSFORMATIONS.map((item) => (
            <div
              key={item.challengeTitle}
              className="flex flex-col justify-between rounded-2xl border border-border/80 bg-card/70 p-5"
            >
              <div>
                <span className="inline-block rounded-md border border-rose-500/30 bg-rose-500/10 px-2.5 py-0.5 text-[10px] font-semibold uppercase tracking-wider text-rose-400">
                  {item.challengeTag}
                </span>
                <h3 className="mt-3 text-base font-semibold text-foreground">
                  {item.challengeTitle}
                </h3>
                <p className="mt-1.5 text-xs leading-relaxed text-muted-foreground">
                  {item.challengeDesc}
                </p>
              </div>

              <div className="my-4 flex justify-center">
                <div className="flex h-7 w-7 items-center justify-center rounded-full border border-border bg-background/80 text-muted-foreground">
                  <ArrowDown className="h-3.5 w-3.5" />
                </div>
              </div>

              <div className="rounded-xl border border-primary/25 bg-primary/5 p-3.5">
                <div className="flex items-center gap-1.5 text-[10px] font-semibold uppercase tracking-wider text-cyan-400">
                  <CheckCircle2 className="h-3.5 w-3.5" />
                  {item.solutionTag}
                </div>
                <p className="mt-1.5 text-xs leading-relaxed text-foreground/90">
                  {item.solutionDesc}
                </p>
              </div>
            </div>
          ))}
        </div>
      </section>
    </>
  );
}
