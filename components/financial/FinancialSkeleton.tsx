"use client";

import React from "react";
import { Skeleton } from "@/components/ui/skeleton";

interface FinancialSkeletonProps {
  variant?: "dashboard" | "table" | "chart" | "kpis";
}

export function FinancialSkeleton({ variant = "dashboard" }: FinancialSkeletonProps) {
  const KpiSkeletons = () => (
    <div className="grid gap-4 grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 xl:grid-cols-5">
      {Array.from({ length: 5 }).map((_, i) => (
        <div key={i} className="rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card p-5 space-y-3">
          <div className="flex items-center justify-between">
            <Skeleton className="h-4 w-24 rounded" />
            <Skeleton className="h-8 w-8 rounded-lg" />
          </div>
          <Skeleton className="h-8 w-32 rounded" />
          <Skeleton className="h-3 w-40 rounded" />
          <Skeleton className="h-6 w-full rounded mt-2" />
        </div>
      ))}
    </div>
  );

  const TableSkeleton = () => (
    <div className="rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card overflow-hidden">
      <div className="p-4 border-b border-border/40 dark:border-white/[0.04] flex items-center justify-between">
        <Skeleton className="h-8 w-48 rounded-lg" />
        <Skeleton className="h-8 w-32 rounded-lg" />
      </div>
      <div className="p-4 space-y-4">
        {Array.from({ length: 5 }).map((_, i) => (
          <div key={i} className="flex items-center justify-between gap-4">
            <Skeleton className="h-6 w-1/4 rounded" />
            <Skeleton className="h-6 w-1/6 rounded" />
            <Skeleton className="h-6 w-1/5 rounded" />
            <Skeleton className="h-6 w-12 rounded-full" />
            <Skeleton className="h-6 w-8 rounded" />
          </div>
        ))}
      </div>
    </div>
  );

  const ChartSkeleton = () => (
    <div className="rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card p-5 space-y-4">
      <div className="flex items-center justify-between">
        <Skeleton className="h-5 w-36 rounded" />
        <Skeleton className="h-8 w-44 rounded-lg" />
      </div>
      <Skeleton className="h-[250px] w-full rounded-xl" />
    </div>
  );

  switch (variant) {
    case "kpis":
      return <KpiSkeletons />;
    case "table":
      return <TableSkeleton />;
    case "chart":
      return <ChartSkeleton />;
    case "dashboard":
    default:
      return (
        <div className="space-y-6 w-full animate-pulse-subtle">
          <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
            <div className="space-y-2">
              <Skeleton className="h-4 w-32 rounded" />
              <Skeleton className="h-8 w-64 rounded-md" />
              <Skeleton className="h-4 w-80 rounded" />
            </div>
            <Skeleton className="h-9 w-32 rounded-full" />
          </div>
          <KpiSkeletons />
          <div className="grid gap-6 grid-cols-1 lg:grid-cols-3">
            <div className="lg:col-span-2">
              <ChartSkeleton />
            </div>
            <div className="space-y-4">
              <div className="rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card p-5 space-y-3">
                <Skeleton className="h-5 w-28 rounded" />
                <Skeleton className="h-20 w-full rounded-xl" />
                <Skeleton className="h-20 w-full rounded-xl" />
              </div>
            </div>
          </div>
          <TableSkeleton />
        </div>
      );
  }
}
