import { Sparkles, TrendingUp, Package, Layers, Cpu } from "lucide-react";

const REGION_BARS = [
  { name: "North America", value: "$82.4k", width: "86%", color: "from-violet-500 to-indigo-400" },
  { name: "Europe", value: "$51.2k", width: "62%", color: "from-blue-500 to-cyan-400" },
  { name: "Asia Pacific", value: "$36.9k", width: "44%", color: "from-cyan-500 to-teal-400" },
  { name: "Latin America", value: "$18.9k", width: "24%", color: "from-indigo-500 to-violet-400" },
];

const TOP_PRODUCTS = [
  {
    name: "ProBook Ultra 15",
    category: "Electronics · 412 units",
    revenue: "$64,200",
    icon: Cpu,
    accent: "bg-violet-500/15 text-violet-400",
  },
  {
    name: "ErgoChair Studio",
    category: "Home & Office · 318 units",
    revenue: "$48,950",
    icon: Layers,
    accent: "bg-blue-500/15 text-blue-400",
  },
  {
    name: "CloudSync Pro Hub",
    category: "Accessories · 504 units",
    revenue: "$36,120",
    icon: Package,
    accent: "bg-cyan-500/15 text-cyan-400",
  },
];

export function HeroDashboardPreview() {
  return (
    <div className="relative mx-auto mt-12 max-w-4xl">
      {/* Subtle ambient glow behind preview */}
      <div className="pointer-events-none absolute -inset-4 -z-10 rounded-3xl bg-gradient-to-tr from-violet-600/20 via-blue-500/10 to-cyan-400/20 blur-2xl" />

      <div className="overflow-hidden rounded-2xl border border-border/80 bg-card/95 shadow-2xl shadow-black/30 backdrop-blur-md">
        {/* Window Chrome */}
        <div className="flex items-center justify-between border-b border-border/70 bg-muted/30 px-4 py-3">
          <div className="flex items-center gap-1.5">
            <span className="h-2.5 w-2.5 rounded-full bg-rose-500/80" />
            <span className="h-2.5 w-2.5 rounded-full bg-amber-400/80" />
            <span className="h-2.5 w-2.5 rounded-full bg-emerald-500/80" />
          </div>
          <span className="text-[11px] font-medium text-muted-foreground">
            InsightFlow AI · Acme Retail · Live Overview
          </span>
          <span className="hidden rounded-full border border-emerald-500/30 bg-emerald-500/10 px-2 py-0.5 text-[10px] font-medium text-emerald-400 sm:inline-flex">
            Synced
          </span>
        </div>

        <div className="space-y-4 p-4 sm:p-6">
          {/* Top 3 KPI Summary Row */}
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-3 sm:gap-4">
            <div className="rounded-xl border border-border/70 bg-background/60 p-3.5 sm:p-4">
              <p className="text-[10px] font-semibold uppercase tracking-wider text-muted-foreground">
                Revenue
              </p>
              <div className="mt-1 flex items-baseline justify-between sm:block">
                <p className="font-display text-xl font-semibold tracking-tight tabular-nums sm:text-2xl">
                  $189,450
                </p>
                <p className="mt-0.5 text-[11px] font-medium text-emerald-400 tabular-nums">
                  +18.2%
                </p>
              </div>
            </div>
            <div className="rounded-xl border border-border/70 bg-background/60 p-3.5 sm:p-4">
              <p className="text-[10px] font-semibold uppercase tracking-wider text-muted-foreground">
                Profit
              </p>
              <div className="mt-1 flex items-baseline justify-between sm:block">
                <p className="font-display text-xl font-semibold tracking-tight tabular-nums sm:text-2xl">
                  $62,890
                </p>
                <p className="mt-0.5 text-[11px] font-medium text-emerald-400 tabular-nums">
                  +14.7%
                </p>
              </div>
            </div>
            <div className="rounded-xl border border-border/70 bg-background/60 p-3.5 sm:p-4">
              <p className="text-[10px] font-semibold uppercase tracking-wider text-muted-foreground">
                Orders
              </p>
              <div className="mt-1 flex items-baseline justify-between sm:block">
                <p className="font-display text-xl font-semibold tracking-tight tabular-nums sm:text-2xl">
                  1,840
                </p>
                <p className="mt-0.5 text-[11px] font-medium text-emerald-400 tabular-nums">
                  +9.1%
                </p>
              </div>
            </div>
          </div>

          {/* Revenue Overview Chart + AI Insight Summary */}
          <div className="grid gap-4 lg:grid-cols-5">
            <div className="rounded-xl border border-border/70 bg-background/60 p-4 lg:col-span-3">
              <div className="flex items-center justify-between">
                <span className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                  Revenue Overview
                </span>
                <span className="rounded-md border border-cyan-500/30 bg-cyan-500/10 px-2 py-0.5 text-[10px] font-medium text-cyan-400">
                  +18.2% vs Last Month
                </span>
              </div>

              <div className="relative mt-4 h-36 w-full">
                <div className="absolute right-3 top-1 z-10 rounded-md border border-primary/40 bg-card/90 px-2 py-1 text-[10px] font-semibold text-foreground shadow-sm">
                  $189.4k · Jun
                </div>
                <svg
                  viewBox="0 0 420 120"
                  className="h-full w-full overflow-visible"
                  preserveAspectRatio="none"
                >
                  <defs>
                    <linearGradient id="heroAreaGrad" x1="0" y1="0" x2="0" y2="1">
                      <stop offset="0%" stopColor="#8b5cf6" stopOpacity="0.45" />
                      <stop offset="100%" stopColor="#06b6d4" stopOpacity="0.0" />
                    </linearGradient>
                    <linearGradient id="heroLineGrad" x1="0" y1="0" x2="1" y2="0">
                      <stop offset="0%" stopColor="#3b82f6" />
                      <stop offset="50%" stopColor="#8b5cf6" />
                      <stop offset="100%" stopColor="#22d3ee" />
                    </linearGradient>
                  </defs>
                  {/* Subtle grid lines */}
                  <line x1="0" y1="25" x2="420" y2="25" stroke="currentColor" strokeOpacity="0.06" />
                  <line x1="0" y1="60" x2="420" y2="60" stroke="currentColor" strokeOpacity="0.06" />
                  <line x1="0" y1="95" x2="420" y2="95" stroke="currentColor" strokeOpacity="0.06" />
                  <path
                    d="M0,104 C55,95 95,72 145,70 C195,68 235,54 285,42 C335,30 375,26 420,12 L420,120 L0,120 Z"
                    fill="url(#heroAreaGrad)"
                  />
                  <path
                    d="M0,104 C55,95 95,72 145,70 C195,68 235,54 285,42 C335,30 375,26 420,12"
                    fill="none"
                    stroke="url(#heroLineGrad)"
                    strokeWidth="2.5"
                    strokeLinecap="round"
                  />
                  <circle cx="420" cy="12" r="4" fill="#22d3ee" />
                </svg>
                <div className="mt-1 flex justify-between text-[10px] text-muted-foreground">
                  <span>Jan</span>
                  <span>Feb</span>
                  <span>Mar</span>
                  <span>Apr</span>
                  <span>May</span>
                  <span>Jun</span>
                </div>
              </div>
            </div>

            <div className="flex flex-col justify-between rounded-xl border border-primary/30 bg-gradient-to-b from-primary/10 to-background/60 p-4 lg:col-span-2">
              <div>
                <div className="flex items-center justify-between">
                  <span className="inline-flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wider text-primary">
                    <Sparkles className="h-3.5 w-3.5" />
                    AI Insight Summary
                  </span>
                  <span className="text-[10px] font-medium text-cyan-400">
                    Live Analysis
                  </span>
                </div>
                <p className="mt-3 text-xs leading-relaxed text-foreground/90">
                  Revenue increased by{" "}
                  <span className="font-semibold text-cyan-400">18.2%</span>{" "}
                  compared to last month. Growth was driven by{" "}
                  <span className="font-medium text-foreground">Electronics</span>{" "}
                  demand in North America and higher average order value.
                </p>
              </div>
              <div className="mt-4 flex items-center justify-between border-t border-border/60 pt-3 text-[11px]">
                <span className="inline-flex items-center gap-1.5 text-muted-foreground">
                  <span className="h-2 w-2 rounded-full bg-emerald-400" />
                  Confidence: High
                </span>
                <span className="inline-flex items-center gap-1 font-semibold text-emerald-400">
                  <TrendingUp className="h-3 w-3" />
                  +18.2%
                </span>
              </div>
            </div>
          </div>

          {/* Regional Sales & Top Products */}
          <div className="grid gap-4 lg:grid-cols-2">
            <div className="rounded-xl border border-border/70 bg-background/60 p-4">
              <div className="mb-3 flex items-center justify-between">
                <span className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                  Sales by Region
                </span>
                <span className="text-[10px] text-muted-foreground">
                  4 active regions
                </span>
              </div>
              <div className="space-y-3">
                {REGION_BARS.map((region) => (
                  <div key={region.name} className="space-y-1">
                    <div className="flex items-center justify-between text-xs">
                      <span className="text-foreground/90">{region.name}</span>
                      <span className="font-medium text-foreground">{region.value}</span>
                    </div>
                    <div className="h-1.5 w-full overflow-hidden rounded-full bg-secondary">
                      <div
                        className={`h-full rounded-full bg-gradient-to-r ${region.color}`}
                        style={{ width: region.width }}
                      />
                    </div>
                  </div>
                ))}
              </div>
            </div>

            <div className="rounded-xl border border-border/70 bg-background/60 p-4">
              <div className="mb-3 flex items-center justify-between">
                <span className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                  Top Performing Products
                </span>
                <span className="text-[10px] text-muted-foreground">
                  By revenue
                </span>
              </div>
              <div className="space-y-2.5">
                {TOP_PRODUCTS.map((product) => {
                  const Icon = product.icon;
                  return (
                    <div
                      key={product.name}
                      className="flex items-center justify-between rounded-lg border border-border/50 bg-card/50 px-3 py-2"
                    >
                      <div className="flex items-center gap-2.5">
                        <div
                          className={`flex h-7 w-7 items-center justify-center rounded-md ${product.accent}`}
                        >
                          <Icon className="h-3.5 w-3.5" />
                        </div>
                        <div>
                          <p className="text-xs font-medium text-foreground">
                            {product.name}
                          </p>
                          <p className="text-[10px] text-muted-foreground">
                            {product.category}
                          </p>
                        </div>
                      </div>
                      <span className="text-xs font-semibold text-foreground">
                        {product.revenue}
                      </span>
                    </div>
                  );
                })}
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
