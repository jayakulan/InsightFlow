"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useTheme } from "next-themes";
import { KeyRound, Loader2, Lock, Mail } from "lucide-react";
import { loginSchema, type LoginFormValues } from "@/lib/validations/auth";
import { authService } from "@/services/auth.service";
import { workspaceService } from "@/services/workspace.service";
import { ApiError } from "@/lib/api/client";
import { useAuthStore } from "@/stores/auth-store";
import { useWorkspaceStore } from "@/stores/workspace-store";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";

export default function LoginPage() {
  const router = useRouter();
  const { setTheme } = useTheme();
  const setAuth = useAuthStore((s) => s.setAuth);
  const setWorkspaces = useWorkspaceStore((s) => s.setWorkspaces);

  const [serverError, setServerError] = useState<string | null>(null);

  const {
    register,
    setValue,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
  });

  const onSubmit = async (values: LoginFormValues) => {
    setServerError(null);
    try {
      const response = await authService.login(values);
      setAuth(response.accessToken, response.expiresAtUtc, response.user);
      if (
        response.user.preferredTheme === "light" ||
        response.user.preferredTheme === "dark"
      ) {
        setTheme(response.user.preferredTheme);
      }
      try {
        const workspaces = await workspaceService.getAll();
        setWorkspaces(workspaces);
      } catch {
        // Non-fatal if workspace fetch fails during login transition
      }
      router.push("/dashboard");
    } catch (error) {
      if (error instanceof ApiError) {
        setServerError(error.message);
      } else {
        setServerError(
          "Unable to reach the backend API. Ensure the ASP.NET Core server is running on port 5000."
        );
      }
    }
  };

  const fillDemoCredentials = () => {
    setValue("email", "demo@insightflow.ai", { shouldValidate: true });
    setValue("password", "InsightFlow123!", { shouldValidate: true });
  };

  return (
    <Card className="mx-auto w-full max-w-md border-border/80 bg-card/90 shadow-xl backdrop-blur-sm">
      <CardHeader className="space-y-1.5 pb-4">
        <CardTitle className="font-display text-2xl font-bold tracking-tight">
          Welcome back
        </CardTitle>
        <CardDescription className="text-xs sm:text-sm">
          Sign in to access your InsightFlow AI workspace
        </CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        {serverError && (
          <div className="rounded-lg border border-destructive/40 bg-destructive/10 px-3 py-2.5 text-xs text-destructive">
            {serverError}
          </div>
        )}

        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
          <div className="space-y-1.5">
            <label className="text-xs font-medium text-foreground" htmlFor="email">
              Work Email
            </label>
            <div className="relative">
              <Mail className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-muted-foreground" />
              <Input
                id="email"
                type="email"
                placeholder="demo@insightflow.ai"
                autoComplete="email"
                className="h-10 pl-9"
                {...register("email")}
              />
            </div>
            {errors.email && (
              <p className="text-xs text-destructive">{errors.email.message}</p>
            )}
          </div>

          <div className="space-y-1.5">
            <div className="flex items-center justify-between">
              <label
                className="text-xs font-medium text-foreground"
                htmlFor="password"
              >
                Password
              </label>
              <Link
                href="/forgot-password"
                className="text-xs font-medium text-primary hover:underline"
              >
                Forgot password?
              </Link>
            </div>
            <div className="relative">
              <Lock className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-muted-foreground" />
              <Input
                id="password"
                type="password"
                placeholder="••••••••"
                autoComplete="current-password"
                className="h-10 pl-9"
                {...register("password")}
              />
            </div>
            {errors.password && (
              <p className="text-xs text-destructive">{errors.password.message}</p>
            )}
          </div>

          <Button
            type="submit"
            className="h-10 w-full bg-gradient-to-r from-violet-600 to-blue-500 text-white shadow-md shadow-violet-500/20 hover:from-violet-500 hover:to-blue-400"
            disabled={isSubmitting}
          >
            {isSubmitting ? (
              <>
                <Loader2 className="h-4 w-4 animate-spin" />
                Signing in...
              </>
            ) : (
              "Sign in"
            )}
          </Button>
        </form>

        <div className="relative py-1">
          <div className="absolute inset-0 flex items-center">
            <span className="w-full border-t border-border" />
          </div>
          <div className="relative flex justify-center text-[10px] uppercase tracking-wider">
            <span className="bg-card px-2 text-muted-foreground">
              Quick Demo Access
            </span>
          </div>
        </div>

        <Button
          type="button"
          variant="outline"
          className="h-10 w-full text-xs"
          onClick={fillDemoCredentials}
        >
          <KeyRound className="h-3.5 w-3.5 text-primary" />
          Fill Seeded Demo Credentials
        </Button>

        <p className="pt-1 text-center text-xs text-muted-foreground">
          Don&apos;t have an account?{" "}
          <Link href="/register" className="font-medium text-primary hover:underline">
            Create an account
          </Link>
        </p>
      </CardContent>
    </Card>
  );
}
