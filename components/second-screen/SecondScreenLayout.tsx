"use client";

import type { ReactNode } from "react";
import { useRouter } from "next/navigation";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import { ArrowLeft } from "lucide-react";

export type SecondScreenBreadcrumb = {
  label: string;
  href?: string;
};

export function SecondScreenLayout({
  title,
  description,
  breadcrumbs,
  backHref,
  onBack,
  primaryAction,
  secondaryActions,
  children,
  footer,
  className,
  mainClassName,
}: {
  title: string;
  description?: string;
  breadcrumbs?: SecondScreenBreadcrumb[];
  backHref?: string;
  onBack?: () => void;
  primaryAction?: ReactNode;
  secondaryActions?: ReactNode;
  children: ReactNode;
  footer?: ReactNode;
  className?: string;
  mainClassName?: string;
}) {
  const router = useRouter();

  const handleBack = () => {
    if (onBack) {
      onBack();
      return;
    }

    if (backHref) {
      router.push(backHref);
      return;
    }

    router.back();
  };

  return (
    <div className={cn("min-h-[calc(100vh-1px)] bg-transparent px-6 py-6", className)}>
      <div className="mx-auto w-full max-w-[1600px] space-y-6">
        <header className="space-y-3">
          {breadcrumbs?.length ? <Breadcrumbs items={breadcrumbs} /> : null}

          <div className="flex flex-col gap-3 lg:flex-row lg:items-start lg:justify-between">
            <div className="min-w-0">
              <h1 className="text-2xl font-semibold tracking-tight text-slate-950">{title}</h1>
              {description ? (
                <p className="mt-1 max-w-3xl text-[15px] leading-relaxed text-slate-600">{description}</p>
              ) : null}
            </div>

            <div className="flex shrink-0 flex-wrap items-center justify-start gap-2 lg:justify-end">
              <Button
                variant="outline"
                type="button"
                onClick={handleBack}
                className="h-10 rounded-xl gap-2 bg-white shadow-[0_1px_2px_rgba(15,23,42,0.04)] transition-[transform,box-shadow] hover:-translate-y-[1px] hover:shadow-[0_10px_24px_rgba(15,23,42,0.06)] active:translate-y-0"
              >
                <ArrowLeft className="h-4 w-4" />
                Voltar
              </Button>
              {secondaryActions}
              {primaryAction}
            </div>
          </div>
        </header>

        <main className={cn("rounded-[24px] border border-slate-200/70 bg-white p-6 shadow-[0_8px_30px_rgba(15,23,42,0.06)]", mainClassName)}>
          {children}
        </main>

        {footer ? <div>{footer}</div> : null}
      </div>
    </div>
  );
}
