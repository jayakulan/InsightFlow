"use client";

import { useState } from "react";
import { Check, ChevronsUpDown, Layers } from "lucide-react";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { cn } from "@/lib/utils";

export function WorkspaceSelector() {
  const { workspaces, activeWorkspaceId, setActiveWorkspaceId } =
    useWorkspaceStore();
  const [open, setOpen] = useState(false);

  const activeWorkspace =
    workspaces.find((w) => w.id === activeWorkspaceId) ?? workspaces[0];

  return (
    <div className="relative">
      <button
        type="button"
        onClick={() => setOpen((prev) => !prev)}
        className="flex w-full items-center justify-between rounded-lg border border-border bg-background/50 px-3 py-2 text-left text-xs transition-colors hover:bg-secondary/60"
      >
        <div className="flex min-w-0 items-center gap-2">
          <div className="flex h-6 w-6 shrink-0 items-center justify-center rounded-md bg-primary/15 text-primary">
            <Layers className="h-3.5 w-3.5" />
          </div>
          <div className="min-w-0">
            <p className="truncate font-medium text-foreground">
              {activeWorkspace?.name ?? "Select workspace"}
            </p>
            <p className="truncate text-[10px] text-muted-foreground">
              {activeWorkspace?.slug ?? "workspace"}
            </p>
          </div>
        </div>
        <ChevronsUpDown className="h-3.5 w-3.5 shrink-0 text-muted-foreground" />
      </button>

      {open && (
        <>
          <div
            className="fixed inset-0 z-40"
            onClick={() => setOpen(false)}
          />
          <div className="absolute left-0 right-0 z-50 mt-1.5 rounded-lg border border-border bg-popover p-1 shadow-lg">
            {workspaces.map((ws) => {
              const isSelected = ws.id === activeWorkspace?.id;
              return (
                <button
                  key={ws.id}
                  type="button"
                  onClick={() => {
                    setActiveWorkspaceId(ws.id);
                    setOpen(false);
                  }}
                  className={cn(
                    "flex w-full items-center justify-between rounded-md px-2.5 py-2 text-xs transition-colors hover:bg-secondary",
                    isSelected && "bg-secondary/70 font-medium"
                  )}
                >
                  <span className="truncate">{ws.name}</span>
                  {isSelected && <Check className="h-3.5 w-3.5 text-primary" />}
                </button>
              );
            })}
          </div>
        </>
      )}
    </div>
  );
}
