import type { LucideIcon } from "lucide-react";
import { ArrowDownRight, ArrowUpRight, Minus } from "lucide-react";
import { Card, CardContent } from "@/components/ui/card";
import { cn } from "@/lib/utils";

interface KpiCardProps {
  title: string;
  value: string;
  change: number | null | undefined;
  changeLabel?: string;
  icon: LucideIcon;
}

export function KpiCard({
  title,
  value,
  change,
  changeLabel = "vs prior month",
  icon: Icon,
}: KpiCardProps) {
  const hasChange = change !== null && change !== undefined;
  const isPositive = (change ?? 0) >= 0;

  return (
    <Card className="transition-colors hover:border-primary/40">
      <CardContent className="p-5">
        <div className="flex items-center justify-between">
          <span className="text-xs font-medium text-muted-foreground">{title}</span>
          <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/10 text-primary">
            <Icon className="h-4 w-4" />
          </div>
        </div>
        <div className="mt-3 flex items-baseline justify-between gap-2">
          <p className="font-display text-2xl font-semibold tracking-tight text-foreground tabular-nums">
            {value}
          </p>
        </div>
        <div className="mt-2 flex items-center gap-1.5 text-xs">
          {hasChange ? (
            <>
              <span
                className={cn(
                  "inline-flex items-center gap-0.5 font-medium tabular-nums",
                  isPositive
                    ? "text-emerald-500 dark:text-emerald-400"
                    : "text-rose-500 dark:text-rose-400"
                )}
              >
                {isPositive ? (
                  <ArrowUpRight className="h-3.5 w-3.5" />
                ) : (
                  <ArrowDownRight className="h-3.5 w-3.5" />
                )}
                {Math.abs(change).toFixed(1)}%
              </span>
              <span className="text-muted-foreground">{changeLabel}</span>
            </>
          ) : (
            <span className="inline-flex items-center gap-1 text-muted-foreground">
              <Minus className="h-3 w-3" />
              Single period
            </span>
          )}
        </div>
      </CardContent>
    </Card>
  );
}
