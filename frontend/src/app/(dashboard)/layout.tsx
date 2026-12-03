"use client";

import { useEffect, useState, type ReactNode } from "react";
import { useRouter } from "next/navigation";
import { Sidebar } from "@/components/layout/sidebar";
import { Topbar } from "@/components/layout/topbar";
import { useAuthStore } from "@/stores/auth-store";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { workspaceService } from "@/services/workspace.service";
import { useSignalR } from "@/hooks/use-signalr";

export default function DashboardLayout({ children }: { children: ReactNode }) {
  useSignalR();
  const router = useRouter();
  const token = useAuthStore((s) => s.token);
  const clearAuth = useAuthStore((s) => s.clearAuth);
  const setWorkspaces = useWorkspaceStore((s) => s.setWorkspaces);
  const [mobileOpen, setMobileOpen] = useState(false);
  const [dateRange, setDateRange] = useState("Last 12 months");
  const [hydrated, setHydrated] = useState(false);

  useEffect(() => {
    setHydrated(true);
  }, []);

  useEffect(() => {
    if (!hydrated) return;

    if (!token) {
      router.replace("/login");
      return;
    }

    workspaceService
      .getAll()
      .then((data) => {
        setWorkspaces(data);
      })
      .catch((err) => {
        if (err?.status === 401) {
          clearAuth();
          router.replace("/login");
        }
      });
  }, [hydrated, token, setWorkspaces, clearAuth, router]);

  if (!hydrated || !token) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-background text-xs text-muted-foreground">
        Verifying session...
      </div>
    );
  }

  return (
    <div className="flex min-h-screen bg-background text-foreground">
      <Sidebar
        mobileOpen={mobileOpen}
        onCloseMobile={() => setMobileOpen(false)}
      />
      <div className="flex min-w-0 flex-1 flex-col">
        <Topbar
          onOpenMobileMenu={() => setMobileOpen(true)}
          dateRange={dateRange}
          onDateRangeChange={setDateRange}
        />
        <main className="flex-1 p-4 lg:p-6">{children}</main>
      </div>
    </div>
  );
}
