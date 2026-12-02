import Link from "next/link";
import { ArrowRight, CheckCircle2, Cpu, TrendingUp, UploadCloud } from "lucide-react";
import { Logo } from "@/components/shared/logo";
import { Button } from "@/components/ui/button";

const STEPS = [
  {
    step: "01",
    title: "Upload Your Data",
    description:
      "Drag and drop CSV or Excel files into your workspace with automatic column & quality profiling.",
    icon: UploadCloud,
    accent: "bg-violet-500/15 text-violet-400",
    badge: "Drag & drop files here",
    badgeSub: "CSV, XLSX",
  },
  {
    step: "02",
    title: "Let AI Analyze It",
    description:
      "Our .NET analytics engine profiles metrics, detects anomalies, and powers natural-language tool calling.",
    icon: Cpu,
    accent: "bg-blue-500/15 text-blue-400",
    badge: "Running 12 analytics checks",
    badgeSub: "Complete",
  },
  {
    step: "03",
    title: "Make Smarter Decisions",
    description:
      "Explore interactive ECharts dashboards, forward forecasts, and exportable executive reports.",
    icon: TrendingUp,
    accent: "bg-emerald-500/15 text-emerald-400",
    badge: "+18.2% Revenue Opportunity",
    badgeSub: "Verified",
  },
];

export function HowItWorksSection() {
  return (
    <>
      {/* How It Works */}
      <section id="how-it-works" className="mx-auto max-w-6xl px-4 py-16 sm:px-6">
        <div className="mx-auto max-w-2xl text-center">
          <p className="text-[11px] font-semibold uppercase tracking-widest text-primary">
            Simple &amp; Fast Workflow
          </p>
          <h2 className="mt-2.5 text-2xl font-semibold tracking-tight text-foreground sm:text-4xl">
            From Raw Data to Real Insights in Three Steps.
          </h2>
        </div>

        <div className="mt-12 grid gap-5 lg:grid-cols-3">
          {STEPS.map((item) => {
            const Icon = item.icon;
            return (
              <div
                key={item.step}
                className="flex flex-col justify-between rounded-2xl border border-border/80 bg-card/70 p-6"
              >
                <div>
                  <div className="flex items-center justify-between">
                    <div
                      className={`flex h-10 w-10 items-center justify-center rounded-xl ${item.accent}`}
                    >
                      <Icon className="h-5 w-5" />
                    </div>
                    <span className="text-2xl font-semibold tracking-tight text-muted-foreground/30">
                      {item.step}
                    </span>
                  </div>
                  <h3 className="mt-4 text-base font-semibold text-foreground">
                    {item.title}
                  </h3>
                  <p className="mt-2 text-xs leading-relaxed text-muted-foreground">
                    {item.description}
                  </p>
                </div>

                <div className="mt-5 flex items-center justify-between rounded-lg border border-border/70 bg-background/70 px-3 py-2 text-[11px]">
                  <span className="flex items-center gap-1.5 font-medium text-foreground/90">
                    <CheckCircle2 className="h-3.5 w-3.5 text-cyan-400" />
                    {item.badge}
                  </span>
                  <span className="text-muted-foreground">{item.badgeSub}</span>
                </div>
              </div>
            );
          })}
        </div>
      </section>

      {/* Final CTA Card */}
      <section className="mx-auto max-w-5xl px-4 py-12 sm:px-6">
        <div className="relative overflow-hidden rounded-3xl border border-primary/30 bg-gradient-to-b from-primary/15 via-card to-card px-6 py-14 text-center shadow-2xl sm:px-12">
          <div className="pointer-events-none absolute -top-24 left-1/2 h-48 w-96 -translate-x-1/2 rounded-full bg-violet-500/20 blur-3xl" />

          <div className="relative">
            <div className="inline-flex items-center gap-2 rounded-full border border-primary/30 bg-background/60 px-3 py-1 text-[10px] font-semibold uppercase tracking-widest text-primary">
              <span className="h-1.5 w-1.5 rounded-full bg-cyan-400" />
              Ready to Get Started?
            </div>
            <h2 className="mx-auto mt-4 max-w-xl text-2xl font-semibold tracking-tight text-foreground sm:text-4xl">
              Your Next Business Insight Is One Question Away.
            </h2>
            <p className="mx-auto mt-3 max-w-md text-xs text-muted-foreground sm:text-sm">
              Upload your data, ask questions in plain English, and make confident
              decisions faster.
            </p>
            <div className="mt-7 flex flex-wrap items-center justify-center gap-3">
              <Link href="/register">
                <Button
                  size="lg"
                  className="bg-gradient-to-r from-violet-600 to-cyan-500 px-8 text-white shadow-lg shadow-violet-500/25 hover:from-violet-500 hover:to-cyan-400"
                >
                  Get Started Now
                  <ArrowRight className="h-4 w-4" />
                </Button>
              </Link>
            </div>
            <p className="mt-4 text-[11px] text-muted-foreground">
              No credit card required · Instant workspace setup
            </p>
          </div>
        </div>
      </section>

      {/* Footer */}
      <footer className="mt-12 border-t border-border/70 bg-card/40">
        <div className="mx-auto max-w-6xl px-4 py-12 sm:px-6">
          <div className="grid gap-8 sm:grid-cols-2 lg:grid-cols-4">
            <div className="space-y-3">
              <Logo />
              <p className="text-xs leading-relaxed text-muted-foreground">
                AI-powered business intelligence &amp; data analytics platform. Turn
                raw spreadsheets into confident decisions.
              </p>
            </div>

            <div>
              <p className="text-[11px] font-semibold uppercase tracking-wider text-foreground">
                Product
              </p>
              <ul className="mt-3 space-y-2 text-xs text-muted-foreground">
                <li>
                  <a href="#features" className="hover:text-foreground">
                    Features
                  </a>
                </li>
                <li>
                  <a href="#ai-analyst" className="hover:text-foreground">
                    AI Data Analyst
                  </a>
                </li>
                <li>
                  <Link href="/dashboard" className="hover:text-foreground">
                    Analytics Dashboard
                  </Link>
                </li>
                <li>
                  <Link href="/forecasting" className="hover:text-foreground">
                    Forecasting
                  </Link>
                </li>
              </ul>
            </div>

            <div>
              <p className="text-[11px] font-semibold uppercase tracking-wider text-foreground">
                Resources
              </p>
              <ul className="mt-3 space-y-2 text-xs text-muted-foreground">
                <li>
                  <a href="#how-it-works" className="hover:text-foreground">
                    How It Works
                  </a>
                </li>
                <li>
                  <Link href="/login" className="hover:text-foreground">
                    Sign In
                  </Link>
                </li>
                <li>
                  <Link href="/register" className="hover:text-foreground">
                    Create Workspace
                  </Link>
                </li>
              </ul>
            </div>

            <div>
              <p className="text-[11px] font-semibold uppercase tracking-wider text-foreground">
                Platform
              </p>
              <ul className="mt-3 space-y-2 text-xs text-muted-foreground">
                <li>ASP.NET Core + PostgreSQL</li>
                <li>Next.js + Apache ECharts</li>
                <li>Workspace-Isolated Auth</li>
              </ul>
            </div>
          </div>

          <div className="mt-10 border-t border-border/60 pt-6 text-center text-[11px] text-muted-foreground sm:text-left">
            &copy; {new Date().getFullYear()} InsightFlow AI. All rights reserved.
          </div>
        </div>
      </footer>
    </>
  );
}
