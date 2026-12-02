import { Sparkles } from "lucide-react";
import { cn } from "@/lib/utils";

export function Logo({
  collapsed = false,
  className,
}: {
  collapsed?: boolean;
  className?: string;
}) {
  return (
    <div className={cn("flex items-center gap-2.5", className)}>
      <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-gradient-to-br from-violet-500 to-blue-500 text-white shadow-sm shadow-violet-500/25">
        <Sparkles className="h-4 w-4" />
      </div>
      {!collapsed && (
        <div className="flex flex-col leading-none">
          <span className="text-sm font-semibold tracking-tight text-foreground">
            InsightFlow <span className="text-primary">AI</span>
          </span>
          <span className="mt-0.5 text-[10px] font-medium text-muted-foreground">
            Turn Data Into Decisions
          </span>
        </div>
      )}
    </div>
  );
}
