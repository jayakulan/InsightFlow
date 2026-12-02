import Link from "next/link";
import { ArrowRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import { LandingNavbar } from "@/components/landing/landing-navbar";
import { HeroDashboardPreview } from "@/components/landing/hero-dashboard-preview";
import { ProblemSolutionSection } from "@/components/landing/problem-solution-section";
import { FeaturesGridSection } from "@/components/landing/features-grid-section";
import { AiAnalystShowcase } from "@/components/landing/ai-analyst-showcase";
import { HowItWorksSection } from "@/components/landing/how-it-works-section";

export default function LandingPage() {
  return (
    <div className="min-h-screen bg-background text-foreground">
      <LandingNavbar />

      <main>
        {/* Hero Section */}
        <section className="relative overflow-hidden px-4 pb-10 pt-12 sm:px-6 sm:pb-16 sm:pt-20">
          {/* Subtle top radial gradient backdrop */}
          <div className="pointer-events-none absolute inset-x-0 top-0 -z-10 h-[560px] bg-[radial-gradient(ellipse_at_top,rgba(139,92,246,0.16),rgba(59,130,246,0.06)_50%,transparent_80%)]" />

          <div className="mx-auto max-w-3xl text-center">
            <div className="mb-5 inline-flex items-center gap-2 rounded-full border border-emerald-500/30 bg-emerald-500/10 px-3.5 py-1 text-[10px] font-semibold uppercase tracking-widest text-emerald-500 dark:text-emerald-400">
              <span className="h-1.5 w-1.5 rounded-full bg-emerald-400" />
              AI-Powered Business Intelligence
            </div>

            <h1 className="font-display text-3xl font-bold leading-[1.12] tracking-tight text-foreground sm:text-5xl lg:text-6xl">
              Turn Your Data Into{" "}
              <span className="bg-gradient-to-r from-violet-400 via-blue-400 to-cyan-400 bg-clip-text text-transparent">
                Decisions
              </span>{" "}
              with AI.
            </h1>

            <p className="mx-auto mt-5 max-w-2xl text-sm leading-relaxed text-muted-foreground sm:text-base sm:leading-relaxed">
              Stop spending hours analyzing spreadsheets. Upload your data, ask
              questions in plain English, and let AI uncover the insights that
              drive your business forward.
            </p>

            <div className="mt-8 flex flex-col items-center justify-center gap-3 sm:flex-row">
              <Link href="/register" className="w-full sm:w-auto">
                <Button
                  size="lg"
                  className="h-11 w-full bg-gradient-to-r from-violet-600 via-indigo-500 to-cyan-500 px-7 text-white shadow-lg shadow-violet-500/25 hover:from-violet-500 hover:to-cyan-400 sm:w-auto"
                >
                  Start Free
                  <ArrowRight className="h-4 w-4" />
                </Button>
              </Link>
              <a href="#features" className="w-full sm:w-auto">
                <Button
                  variant="outline"
                  size="lg"
                  className="h-11 w-full border-border/80 bg-card/60 px-7 sm:w-auto"
                >
                  Explore Features
                </Button>
              </a>
            </div>

            <p className="mt-4 text-[11px] font-medium text-muted-foreground">
              No credit card required · Instant AI analytics workspace
            </p>
          </div>

          <HeroDashboardPreview />
        </section>

        <ProblemSolutionSection />
        <FeaturesGridSection />
        <AiAnalystShowcase />
        <HowItWorksSection />
      </main>
    </div>
  );
}
