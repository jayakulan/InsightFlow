import Link from "next/link";
import type { ReactNode } from "react";
import { ArrowLeft, BarChart3, Bot, ShieldCheck, Sparkles } from "lucide-react";
import { Logo } from "@/components/shared/logo";
import { ThemeToggle } from "@/components/shared/theme-toggle";

const HIGHLIGHTS = [
  {
    icon: Bot,
    title: "Dataset-Aware AI Analyst",
    description: "Ask questions in plain English backed by deterministic backend calculations.",
  },
  {
    icon: BarChart3,
    title: "Interactive ECharts Dashboards",
    description: "Explore KPIs, revenue trends, category mix, and regional performance.",
  },
  {
    icon: ShieldCheck,
    title: "Workspace-Isolated PostgreSQL",
    description: "Secure JWT authentication with strict per-workspace data boundaries.",
  },
];

export default function AuthLayout({ children }: { children: ReactNode }) {
  return (
    <div className="grid min-h-screen bg-background lg:grid-cols-12">
      {/* Left Brand Showcase Panel */}
      <aside className="relative hidden flex-col justify-between overflow-hidden border-r border-border/70 bg-card/50 p-10 lg:col-span-5 lg:flex xl:p-12">
        <div className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(ellipse_at_top_left,rgba(139,92,246,0.22),rgba(59,130,246,0.08)_45%,transparent_80%)]" />

        <div>
          <Link href="/" className="inline-flex">
            <Logo />
          </Link>

          <div className="mt-12 space-y-5">
            <div className="inline-flex items-center gap-2 rounded-full border border-primary/30 bg-primary/10 px-3 py-1 text-[10px] font-semibold uppercase tracking-widest text-primary">
              <Sparkles className="h-3 w-3" />
              Enterprise BI Platform
            </div>

            <h1 className="font-display text-3xl font-bold leading-tight tracking-tight text-foreground xl:text-4xl">
              Turn raw datasets into{" "}
              <span className="bg-gradient-to-r from-violet-400 via-blue-400 to-cyan-400 bg-clip-text text-transparent">
                confident decisions.
              </span>
            </h1>

            <p className="max-w-md text-sm leading-relaxed text-muted-foreground">
              Connect your business spreadsheets, monitor real-time KPIs, and
              unlock verified AI insights inside isolated team workspaces.
            </p>
          </div>

          <div className="mt-10 space-y-4">
            {HIGHLIGHTS.map((item) => {
              const Icon = item.icon;
              return (
                <div
                  key={item.title}
                  className="flex items-start gap-3.5 rounded-xl border border-border/70 bg-background/50 p-3.5 backdrop-blur-sm"
                >
                  <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-primary/15 text-primary">
                    <Icon className="h-4 w-4" />
                  </div>
                  <div>
                    <p className="text-xs font-semibold text-foreground">
                      {item.title}
                    </p>
                    <p className="mt-0.5 text-[11px] leading-relaxed text-muted-foreground">
                      {item.description}
                    </p>
                  </div>
                </div>
              );
            })}
          </div>
        </div>

        {/* Bottom Mini Metric Card + Copyright */}
        <div className="mt-10 space-y-5">
          <div className="rounded-xl border border-primary/25 bg-gradient-to-r from-violet-500/10 via-card/80 to-cyan-500/10 p-4">
            <div className="flex items-center justify-between">
              <span className="text-[10px] font-semibold uppercase tracking-wider text-muted-foreground">
                Live Workspace Snapshot
              </span>
              <span className="rounded-full bg-emerald-500/15 px-2 py-0.5 text-[10px] font-medium text-emerald-400">
                +18.2% MoM
              </span>
            </div>
            <p className="mt-1.5 font-display text-xl font-bold tracking-tight text-foreground tabular-nums">
              $189,450{" "}
              <span className="text-xs font-normal text-muted-foreground">
                monthly revenue tracked
              </span>
            </p>
          </div>

          <p className="text-[11px] text-muted-foreground">
            &copy; {new Date().getFullYear()} InsightFlow AI · Turn Your Data Into
            Decisions.
          </p>
        </div>
      </aside>

      {/* Right Form Panel */}
      <div className="flex min-h-screen flex-col lg:col-span-7">
        <header className="flex items-center justify-between px-5 py-4 sm:px-8">
          <div className="flex items-center gap-3">
            <Link href="/" className="lg:hidden">
              <Logo />
            </Link>
            <Link
              href="/"
              className="hidden items-center gap-1.5 text-xs font-medium text-muted-foreground transition-colors hover:text-foreground lg:inline-flex"
            >
              <ArrowLeft className="h-3.5 w-3.5" />
              Back to home
            </Link>
          </div>
          <ThemeToggle />
        </header>

        <main className="flex flex-1 items-center justify-center px-4 py-6 sm:px-8 sm:py-10">
          <div className="w-full max-w-lg">{children}</div>
        </main>
      </div>
    </div>
  );
}
