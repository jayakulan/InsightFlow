"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import {
  AlertTriangle,
  BarChart3,
  Bot,
  Database,
  FileText,
  LayoutDashboard,
  Settings,
  TrendingUp,
  X,
} from "lucide-react";
import { Logo } from "@/components/shared/logo";
import { WorkspaceSelector } from "@/components/layout/workspace-selector";
import { cn } from "@/lib/utils";

export const NAV_ITEMS = [
  { label: "Overview", href: "/dashboard", icon: LayoutDashboard },
  { label: "AI Data Analyst", href: "/ai-analyst", icon: Bot },
  { label: "Analytics", href: "/analytics", icon: BarChart3 },
  { label: "Datasets", href: "/datasets", icon: Database },
  { label: "Forecasting", href: "/forecasting", icon: TrendingUp, badge: "Phase 5" },
  { label: "Anomaly Detection", href: "/anomalies", icon: AlertTriangle, badge: "Phase 5" },
  { label: "Reports", href: "/reports", icon: FileText, badge: "Phase 5" },
  { label: "Settings", href: "/settings", icon: Settings },
];

interface SidebarProps {
  mobileOpen: boolean;
  onCloseMobile: () => void;
}

export function Sidebar({ mobileOpen, onCloseMobile }: SidebarProps) {
  const pathname = usePathname();

  const content = (
    <div className="flex h-full flex-col border-r border-border bg-card/60 backdrop-blur-sm">
      <div className="flex h-16 items-center justify-between border-b border-border px-4">
        <Link href="/dashboard" onClick={onCloseMobile}>
          <Logo />
        </Link>
        <button
          type="button"
          onClick={onCloseMobile}
          className="rounded-md p-1 text-muted-foreground hover:bg-secondary lg:hidden"
          aria-label="Close sidebar"
        >
          <X className="h-4 w-4" />
        </button>
      </div>

      <div className="p-3">
        <WorkspaceSelector />
      </div>

      <nav className="flex-1 space-y-1 overflow-y-auto px-3 py-2">
        {NAV_ITEMS.map((item) => {
          const Icon = item.icon;
          const isActive =
            pathname === item.href ||
            (item.href !== "/dashboard" && pathname.startsWith(item.href));

          return (
            <Link
              key={item.href}
              href={item.href}
              onClick={onCloseMobile}
              className={cn(
                "group flex items-center justify-between rounded-lg px-3 py-2 text-xs font-medium transition-colors",
                isActive
                  ? "bg-primary/15 text-primary"
                  : "text-muted-foreground hover:bg-secondary/70 hover:text-foreground"
              )}
            >
              <span className="flex items-center gap-2.5">
                <Icon
                  className={cn(
                    "h-4 w-4 transition-colors",
                    isActive
                      ? "text-primary"
                      : "text-muted-foreground group-hover:text-foreground"
                  )}
                />
                {item.label}
              </span>
              {item.badge && (
                <span className="rounded bg-secondary px-1.5 py-0.5 text-[10px] font-normal text-muted-foreground">
                  {item.badge}
                </span>
              )}
            </Link>
          );
        })}
      </nav>

      <div className="border-t border-border p-3">
        <div className="rounded-lg border border-border/80 bg-background/60 p-3">
          <p className="text-[11px] font-medium text-foreground">
            Phase 1 Foundation
          </p>
          <p className="mt-0.5 text-[11px] text-muted-foreground">
            Sample retail metrics active. Connect datasets in Phase 2.
          </p>
        </div>
      </div>
    </div>
  );

  return (
    <>
      {/* Desktop sidebar */}
      <aside className="hidden w-64 shrink-0 lg:block">{content}</aside>

      {/* Mobile drawer */}
      {mobileOpen && (
        <div className="fixed inset-0 z-50 flex lg:hidden">
          <div
            className="fixed inset-0 bg-black/60 backdrop-blur-xs"
            onClick={onCloseMobile}
          />
          <aside className="relative z-10 w-64 max-w-[80vw] bg-card">
            {content}
          </aside>
        </div>
      )}
    </>
  );
}
