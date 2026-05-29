"use client";

import type { ReactNode } from "react";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { PageTitle } from "@/components/layout/PageTitle";
import type {
  RegistryHeaderProps
} from "./registryTypes";

export function RegistryHeader({
  title,
  subtitle,
  breadcrumbs,
  actions
}: RegistryHeaderProps) {
  return (
    <div className="space-y-2">
      {breadcrumbs?.length ? (
        <Breadcrumbs
          items={
            breadcrumbs as Array<{
              label: string;
              href?: string;
            }>
          }
        />
      ) : null}

      <PageTitle title={title} description={subtitle} actions={actions as ReactNode} />
    </div>
  );
}

