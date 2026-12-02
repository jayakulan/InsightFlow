"use client";

import { useState } from "react";
import { useAuthStore } from "@/stores/auth-store";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { workspaceService } from "@/services/workspace.service";
import { ApiError } from "@/lib/api/client";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Badge } from "@/components/ui/badge";

export default function SettingsPage() {
  const { user, token } = useAuthStore();
  const { workspaces, activeWorkspaceId, setWorkspaces, setActiveWorkspaceId } =
    useWorkspaceStore();

  const activeWorkspace =
    workspaces.find((w) => w.id === activeWorkspaceId) ?? workspaces[0];

  const [newWorkspaceName, setNewWorkspaceName] = useState("");
  const [statusMsg, setStatusMsg] = useState<string | null>(null);
  const [creating, setCreating] = useState(false);

  const handleCreateWorkspace = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newWorkspaceName.trim() || !token) return;
    setStatusMsg(null);

    setCreating(true);
    try {
      const created = await workspaceService.create({
        name: newWorkspaceName.trim(),
      });
      setWorkspaces([...workspaces, created]);
      setActiveWorkspaceId(created.id);
      setNewWorkspaceName("");
      setStatusMsg(`Workspace "${created.name}" created.`);
    } catch (err) {
      setStatusMsg(
        err instanceof ApiError ? err.message : "Failed to create workspace."
      );
    } finally {
      setCreating(false);
    }
  };

  return (
    <div className="mx-auto max-w-3xl space-y-6">
      <Card>
        <CardHeader>
          <div className="flex items-center justify-between">
            <div>
              <CardTitle>User Profile</CardTitle>
              <CardDescription>Your authenticated account details</CardDescription>
            </div>
            <Badge variant="success">Authenticated</Badge>
          </div>
        </CardHeader>
        <CardContent className="grid gap-4 sm:grid-cols-2">
          <div>
            <p className="text-xs text-muted-foreground">Full Name</p>
            <p className="mt-1 text-sm font-medium text-foreground">
              {user?.fullName ?? "—"}
            </p>
          </div>
          <div>
            <p className="text-xs text-muted-foreground">Email</p>
            <p className="mt-1 text-sm font-medium text-foreground">
              {user?.email ?? "—"}
            </p>
          </div>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>Workspace Management</CardTitle>
          <CardDescription>
            Active workspace: {activeWorkspace?.name ?? "None"}
          </CardDescription>
        </CardHeader>
        <CardContent className="space-y-4">
          <form onSubmit={handleCreateWorkspace} className="flex gap-2">
            <Input
              value={newWorkspaceName}
              onChange={(e) => setNewWorkspaceName(e.target.value)}
              placeholder="New workspace name..."
            />
            <Button type="submit" disabled={creating || !newWorkspaceName.trim()}>
              {creating ? "Creating..." : "Create"}
            </Button>
          </form>
          {statusMsg && (
            <p className="text-xs text-muted-foreground">{statusMsg}</p>
          )}
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>Appearance</CardTitle>
          <CardDescription>Switch between dark and light themes</CardDescription>
        </CardHeader>
        <CardContent className="flex items-center justify-between">
          <span className="text-xs text-muted-foreground">
            Theme preference (persisted locally)
          </span>
          <ThemeToggle />
        </CardContent>
      </Card>
    </div>
  );
}
