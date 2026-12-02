"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useTheme } from "next-themes";
import { Layers, Loader2, Lock, Mail, Moon, Sun, User } from "lucide-react";
import { registerSchema, type RegisterFormValues } from "@/lib/validations/auth";
import { authService } from "@/services/auth.service";
import { workspaceService } from "@/services/workspace.service";
import { ApiError } from "@/lib/api/client";
import { useAuthStore } from "@/stores/auth-store";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";

export default function RegisterPage() {
  const router = useRouter();
  const { setTheme } = useTheme();
  const setAuth = useAuthStore((s) => s.setAuth);
  const setWorkspaces = useWorkspaceStore((s) => s.setWorkspaces);
  const [serverError, setServerError] = useState<string | null>(null);

  const {
    register,
    watch,
    setValue,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<RegisterFormValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: {
      preferredTheme: "dark",
    },
  });

  const preferredTheme = watch("preferredTheme");

  const onSubmit = async (values: RegisterFormValues) => {
    setServerError(null);
    try {
      const response = await authService.register({
        fullName: values.fullName,
        email: values.email,
        password: values.password,
        workspaceName: values.workspaceName || undefined,
        workspaceDescription: values.workspaceDescription || undefined,
        preferredTheme: values.preferredTheme,
      });

      setAuth(response.accessToken, response.expiresAtUtc, response.user);
      setTheme(values.preferredTheme);

      try {
        const workspaces = await workspaceService.getAll();
        if (workspaces.length > 0) {
          setWorkspaces(workspaces);
        }
      } catch {
        // Non-fatal
      }
      router.push("/dashboard");
    } catch (error) {
      if (error instanceof ApiError) {
        setServerError(error.message);
      } else {
        setServerError(
          "Unable to reach the backend API. Ensure the ASP.NET Core server and PostgreSQL are running."
        );
      }
    }
  };

  return (
    <Card className="mx-auto w-full border-border/80 bg-card/90 shadow-xl backdrop-blur-sm">
      <CardHeader className="space-y-1.5 pb-4">
        <CardTitle className="font-display text-2xl font-bold tracking-tight">
          Create your account
        </CardTitle>
        <CardDescription className="text-xs sm:text-sm">
          Set up your profile and PostgreSQL-backed analytics workspace
        </CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        {serverError && (
          <div className="rounded-lg border border-destructive/40 bg-destructive/10 px-3 py-2.5 text-xs text-destructive">
            {serverError}
          </div>
        )}

        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
          {/* Row 1: Full Name + Work Email */}
          <div className="grid gap-3.5 sm:grid-cols-2">
            <div className="space-y-1.5">
              <label
                className="text-xs font-medium text-foreground"
                htmlFor="fullName"
              >
                Full Name
              </label>
              <div className="relative">
                <User className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-muted-foreground" />
                <Input
                  id="fullName"
                  placeholder="Alex Morgan"
                  autoComplete="name"
                  className="h-10 pl-9"
                  {...register("fullName")}
                />
              </div>
              {errors.fullName && (
                <p className="text-[11px] text-destructive">
                  {errors.fullName.message}
                </p>
              )}
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-medium text-foreground" htmlFor="email">
                Work Email
              </label>
              <div className="relative">
                <Mail className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-muted-foreground" />
                <Input
                  id="email"
                  type="email"
                  placeholder="alex@company.com"
                  autoComplete="email"
                  className="h-10 pl-9"
                  {...register("email")}
                />
              </div>
              {errors.email && (
                <p className="text-[11px] text-destructive">
                  {errors.email.message}
                </p>
              )}
            </div>
          </div>

          {/* Row 2: Workspace Name + Description */}
          <div className="grid gap-3.5 sm:grid-cols-2">
            <div className="space-y-1.5">
              <label
                className="text-xs font-medium text-foreground"
                htmlFor="workspaceName"
              >
                Workspace Name{" "}
                <span className="text-muted-foreground">(optional)</span>
              </label>
              <div className="relative">
                <Layers className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-muted-foreground" />
                <Input
                  id="workspaceName"
                  placeholder="Acme Analytics"
                  className="h-10 pl-9"
                  {...register("workspaceName")}
                />
              </div>
              {errors.workspaceName && (
                <p className="text-[11px] text-destructive">
                  {errors.workspaceName.message}
                </p>
              )}
            </div>

            <div className="space-y-1.5">
              <label
                className="text-xs font-medium text-foreground"
                htmlFor="workspaceDescription"
              >
                Workspace Goal{" "}
                <span className="text-muted-foreground">(optional)</span>
              </label>
              <Input
                id="workspaceDescription"
                placeholder="Retail sales & revenue BI"
                className="h-10"
                {...register("workspaceDescription")}
              />
              {errors.workspaceDescription && (
                <p className="text-[11px] text-destructive">
                  {errors.workspaceDescription.message}
                </p>
              )}
            </div>
          </div>

          {/* Row 3: Preferred Theme (stored in ApplicationUser.PreferredTheme) */}
          <div className="space-y-1.5">
            <span className="text-xs font-medium text-foreground">
              Preferred Interface Theme
            </span>
            <div className="grid grid-cols-2 gap-2.5">
              <button
                type="button"
                onClick={() => setValue("preferredTheme", "dark")}
                className={cn(
                  "flex h-9 items-center justify-center gap-2 rounded-lg border text-xs font-medium transition-colors",
                  preferredTheme === "dark"
                    ? "border-primary bg-primary/15 text-primary"
                    : "border-border bg-background/50 text-muted-foreground hover:text-foreground"
                )}
              >
                <Moon className="h-3.5 w-3.5" />
                Dark Theme
              </button>
              <button
                type="button"
                onClick={() => setValue("preferredTheme", "light")}
                className={cn(
                  "flex h-9 items-center justify-center gap-2 rounded-lg border text-xs font-medium transition-colors",
                  preferredTheme === "light"
                    ? "border-primary bg-primary/15 text-primary"
                    : "border-border bg-background/50 text-muted-foreground hover:text-foreground"
                )}
              >
                <Sun className="h-3.5 w-3.5" />
                Light Theme
              </button>
            </div>
          </div>

          {/* Row 4: Password + Confirm Password */}
          <div className="grid gap-3.5 sm:grid-cols-2">
            <div className="space-y-1.5">
              <label
                className="text-xs font-medium text-foreground"
                htmlFor="password"
              >
                Password
              </label>
              <div className="relative">
                <Lock className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-muted-foreground" />
                <Input
                  id="password"
                  type="password"
                  placeholder="Min 8 chars, A-z & 0-9"
                  autoComplete="new-password"
                  className="h-10 pl-9"
                  {...register("password")}
                />
              </div>
              {errors.password && (
                <p className="text-[11px] text-destructive">
                  {errors.password.message}
                </p>
              )}
            </div>

            <div className="space-y-1.5">
              <label
                className="text-xs font-medium text-foreground"
                htmlFor="confirmPassword"
              >
                Confirm Password
              </label>
              <div className="relative">
                <Lock className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-muted-foreground" />
                <Input
                  id="confirmPassword"
                  type="password"
                  placeholder="Re-enter password"
                  autoComplete="new-password"
                  className="h-10 pl-9"
                  {...register("confirmPassword")}
                />
              </div>
              {errors.confirmPassword && (
                <p className="text-[11px] text-destructive">
                  {errors.confirmPassword.message}
                </p>
              )}
            </div>
          </div>

          <Button
            type="submit"
            className="h-10 w-full bg-gradient-to-r from-violet-600 to-blue-500 text-white shadow-md shadow-violet-500/20 hover:from-violet-500 hover:to-blue-400"
            disabled={isSubmitting}
          >
            {isSubmitting ? (
              <>
                <Loader2 className="h-4 w-4 animate-spin" />
                Creating workspace...
              </>
            ) : (
              "Create account"
            )}
          </Button>
        </form>

        <p className="pt-1 text-center text-xs text-muted-foreground">
          Already have an account?{" "}
          <Link href="/login" className="font-medium text-primary hover:underline">
            Sign in
          </Link>
        </p>
      </CardContent>
    </Card>
  );
}
