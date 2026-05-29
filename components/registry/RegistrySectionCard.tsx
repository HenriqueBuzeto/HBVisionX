"use client";

import type { ReactNode } from "react";

export function RegistrySectionCard({
  title,
  description,
  children
}: {
  title: string;
  description?: string;
  children: ReactNode;
}) {
  return (
    <section className="rounded-[20px] border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.05] p-5 shadow-[0_10px_40px_rgba(0,0,0,0.08)] backdrop-blur-md transition-[transform,box-shadow] duration-200 ease-out hover:-translate-y-[1px] hover:shadow-[0_16px_54px_rgba(0,0,0,0.10)]">
      <div>
        <h2 className="text-sm font-medium tracking-wide text-foreground">{title}</h2>
        {description ? (
          <p className="mt-1 text-xs text-muted-foreground">{description}</p>
        ) : null}
      </div>
      <div className="mt-4">{children}</div>
    </section>
  );
}

