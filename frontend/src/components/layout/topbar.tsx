"use client";

import { useState } from "react";
import { usePathname, useRouter } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Bell,
  Calendar,
  CheckCheck,
  ChevronDown,
  LogOut,
  Menu,
  Search,
  User as UserIcon,
} from "lucide-react";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { NAV_ITEMS } from "@/components/layout/sidebar";
import { useAuthStore } from "@/stores/auth-store";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { useRealtimeStore } from "@/stores/realtime-store";
import { authService } from "@/services/auth.service";
import { healthService } from "@/services/health.service";
import { intelligenceService } from "@/services/intelligence.service";
import { cn } from "@/lib/utils";

const DATE_RANGES = ["Last 30 days", "Last 90 days", "Last 12 months", "Year to date"];

interface TopbarProps {
  onOpenMobileMenu: () => void;
  dateRange: string;
  onDateRangeChange: (value: string) => void;
}

export function Topbar({
  onOpenMobileMenu,
  dateRange,
  onDateRangeChange,
}: TopbarProps) {
  const pathname = usePathname();
  const router = useRouter();
  const queryClient = useQueryClient();
  const { user, clearAuth } = useAuthStore();
  const activeWorkspaceId = useWorkspaceStore((s) => s.activeWorkspaceId);
  const signalrConnected = useRealtimeStore((s) => s.connected);

  const [profileOpen, setProfileOpen] = useState(false);
  const [notifOpen, setNotifOpen] = useState(false);
  const [searchQuery, setSearchQuery] = useState("");

  const { data: health, isError: healthError } = useQuery({
    queryKey: ["api-health"],
    queryFn: healthService.check,
    retry: 0,
    refetchInterval: 60_000,
  });

  const { data: notifications } = useQuery({
    queryKey: ["notifications", activeWorkspaceId],
    queryFn: () => intelligenceService.getNotifications(activeWorkspaceId!),
    enabled: Boolean(activeWorkspaceId),
  });

  const markReadMutation = useMutation({
    mutationFn: (id: string) => intelligenceService.markNotificationRead(id),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: ["notifications", activeWorkspaceId] }),
  });

  const markAllMutation = useMutation({
    mutationFn: () => intelligenceService.markAllNotificationsRead(activeWorkspaceId!),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: ["notifications", activeWorkspaceId] }),
  });

  const unreadCount = (notifications ?? []).filter((n) => !n.isRead).length;

  const currentNav =
    NAV_ITEMS.find((item) => pathname === item.href) ??
    NAV_ITEMS.find((item) => pathname.startsWith(item.href) && item.href !== "/dashboard") ??
    NAV_ITEMS[0];

  const handleLogout = async () => {
    try {
      await authService.logout();
    } catch {
      // Clear local auth regardless
    } finally {
      clearAuth();
      router.push("/login");
    }
  };

  return (
    <header className="sticky top-0 z-30 flex h-16 shrink-0 items-center justify-between gap-4 border-b border-border bg-background/80 px-4 backdrop-blur-md lg:px-6">
      <div className="flex items-center gap-3">
        <button
          type="button"
          onClick={onOpenMobileMenu}
          className="inline-flex h-9 w-9 items-center justify-center rounded-lg border border-border text-muted-foreground hover:bg-secondary lg:hidden"
          aria-label="Open navigation"
        >
          <Menu className="h-4 w-4" />
        </button>
        <div>
          <div className="flex items-center gap-1.5 text-[11px] text-muted-foreground">
            <span>Workspace</span>
            <span>/</span>
            <span className="text-foreground">{currentNav.label}</span>
          </div>
          <h1 className="text-sm font-semibold tracking-tight text-foreground sm:text-base">
            {currentNav.label}
          </h1>
        </div>
      </div>

      <div className="flex items-center gap-2.5">
        <div className="relative hidden md:block">
          <Search className="pointer-events-none absolute left-2.5 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-muted-foreground" />
          <input
            type="search"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Search metrics, datasets..."
            className="h-9 w-52 rounded-lg border border-border bg-card/70 pl-8 pr-3 text-xs text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring"
          />
        </div>

        <div className="hidden items-center gap-1.5 rounded-lg border border-border bg-card/70 px-2.5 py-1.5 text-xs sm:flex">
          <Calendar className="h-3.5 w-3.5 text-muted-foreground" />
          <select
            value={dateRange}
            onChange={(e) => onDateRangeChange(e.target.value)}
            aria-label="Date range"
            className="bg-transparent text-xs font-medium text-foreground focus:outline-none"
          >
            {DATE_RANGES.map((range) => (
              <option key={range} value={range} className="bg-popover text-popover-foreground">
                {range}
              </option>
            ))}
          </select>
        </div>

        {/* Backend API & SignalR connectivity pill */}
        <div
          title={
            health
              ? `API: ${health.status} | DB: ${health.database} | SignalR: ${signalrConnected ? "Live" : "Connecting"}`
              : "Backend API offline"
          }
          className="hidden items-center gap-1.5 rounded-full border border-border bg-card/70 px-2.5 py-1 text-[11px] xl:flex"
        >
          <span
            className={cn(
              "h-2 w-2 rounded-full",
              health && !healthError
                ? signalrConnected
                  ? "bg-emerald-500"
                  : "bg-blue-500"
                : "bg-amber-500"
            )}
          />
          <span className="text-muted-foreground">
            {health && !healthError
              ? signalrConnected
                ? "Live Connected"
                : "API Connected"
              : "API Offline"}
          </span>
        </div>

        {/* Notifications Bell + Dropdown */}
        <div className="relative">
          <button
            type="button"
            onClick={() => setNotifOpen((p) => !p)}
            aria-label="Notifications"
            className="relative inline-flex h-9 w-9 items-center justify-center rounded-lg border border-border bg-card/70 text-muted-foreground transition-colors hover:bg-secondary hover:text-foreground"
          >
            <Bell className="h-4 w-4" />
            {unreadCount > 0 && (
              <span className="absolute -right-1 -top-1 flex h-4 min-w-[16px] items-center justify-center rounded-full bg-primary px-1 text-[10px] font-semibold text-primary-foreground">
                {unreadCount > 9 ? "9+" : unreadCount}
              </span>
            )}
          </button>

          {notifOpen && (
            <>
              <div
                className="fixed inset-0 z-40"
                onClick={() => setNotifOpen(false)}
              />
              <div className="absolute right-0 z-50 mt-1.5 w-80 rounded-xl border border-border bg-popover p-2 shadow-xl">
                <div className="flex items-center justify-between border-b border-border px-2 pb-2">
                  <span className="text-xs font-semibold text-foreground">
                    Notifications ({unreadCount} unread)
                  </span>
                  {unreadCount > 0 && activeWorkspaceId && (
                    <button
                      type="button"
                      onClick={() => markAllMutation.mutate()}
                      className="inline-flex items-center gap-1 text-[11px] text-primary hover:underline"
                    >
                      <CheckCheck className="h-3 w-3" />
                      Mark all read
                    </button>
                  )}
                </div>

                <div className="mt-1 max-h-72 space-y-1 overflow-y-auto">
                  {!notifications || notifications.length === 0 ? (
                    <p className="py-6 text-center text-xs text-muted-foreground">
                      No notifications yet.
                    </p>
                  ) : (
                    notifications.map((n) => (
                      <button
                        key={n.id}
                        type="button"
                        onClick={() => {
                          if (!n.isRead) markReadMutation.mutate(n.id);
                        }}
                        className={cn(
                          "w-full rounded-lg px-2.5 py-2 text-left text-xs transition-colors hover:bg-secondary/60",
                          !n.isRead && "bg-primary/5"
                        )}
                      >
                        <div className="flex items-center justify-between gap-2">
                          <span className="font-medium text-foreground">
                            {n.title}
                          </span>
                          {!n.isRead && (
                            <span className="h-1.5 w-1.5 shrink-0 rounded-full bg-primary" />
                          )}
                        </div>
                        <p className="mt-0.5 text-[11px] leading-snug text-muted-foreground">
                          {n.message}
                        </p>
                      </button>
                    ))
                  )}
                </div>
              </div>
            </>
          )}
        </div>

        <ThemeToggle />

        <div className="relative">
          <button
            type="button"
            onClick={() => setProfileOpen((p) => !p)}
            className="flex items-center gap-2 rounded-lg border border-border bg-card/70 px-2.5 py-1.5 text-xs transition-colors hover:bg-secondary"
          >
            <div className="flex h-6 w-6 items-center justify-center rounded-full bg-primary/20 text-[11px] font-semibold text-primary">
              {user?.fullName?.charAt(0)?.toUpperCase() ?? "A"}
            </div>
            <span className="hidden max-w-[100px] truncate font-medium sm:inline">
              {user?.fullName ?? "Account"}
            </span>
            <ChevronDown className="h-3.5 w-3.5 text-muted-foreground" />
          </button>

          {profileOpen && (
            <>
              <div
                className="fixed inset-0 z-40"
                onClick={() => setProfileOpen(false)}
              />
              <div className="absolute right-0 z-50 mt-1.5 w-56 rounded-lg border border-border bg-popover p-1.5 shadow-lg">
                <div className="border-b border-border px-2.5 py-2">
                  <p className="truncate text-xs font-medium text-foreground">
                    {user?.fullName ?? "Account"}
                  </p>
                  <p className="truncate text-[11px] text-muted-foreground">
                    {user?.email ?? ""}
                  </p>
                </div>
                <button
                  type="button"
                  onClick={() => {
                    setProfileOpen(false);
                    router.push("/settings");
                  }}
                  className="mt-1 flex w-full items-center gap-2 rounded-md px-2.5 py-1.5 text-xs text-foreground hover:bg-secondary"
                >
                  <UserIcon className="h-3.5 w-3.5 text-muted-foreground" />
                  Profile &amp; Settings
                </button>
                <button
                  type="button"
                  onClick={handleLogout}
                  className="flex w-full items-center gap-2 rounded-md px-2.5 py-1.5 text-xs text-destructive hover:bg-destructive/10"
                >
                  <LogOut className="h-3.5 w-3.5" />
                  Sign out
                </button>
              </div>
            </>
          )}
        </div>
      </div>
    </header>
  );
}
