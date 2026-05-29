"use client";

import type { RegistryStatusCardProps, RegistryEntityStatus } from "./registryTypes";
import { StatusBadge } from "@/components/status/StatusBadge";

function statusToVariant(status: RegistryEntityStatus): "default" | "success" | "warning" | "error" {
  switch (status) {
    case "active":
      return "success";
    case "inactive":
      return "warning";
    case "blocked":
      return "error";
    default:
      return "default";
  }
}

export function RegistryStatusCard({
  code,
  status,
  createdAt,
  updatedAt,
  branchName
}: RegistryStatusCardProps) {
  const createdLabel = createdAt ? new Date(createdAt).toLocaleDateString("pt-BR") : "—";
  const updatedLabel = updatedAt ? new Date(updatedAt).toLocaleDateString("pt-BR") : "—";

  const statusLabel =
    status === "active" ? "Ativo" : status === "inactive" ? "Inativo" : "Bloqueado";

  return (
    <div className="rounded-xl border border-border/80 bg-card/70 p-4 shadow-card dark:bg-card/60 backdrop-blur-md">
      <div className="flex items-start justify-between gap-3">
        <div>
          <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">
            ID / código
          </p>
          <p className="mt-1 text-sm font-semibold text-foreground">{code}</p>
        </div>
        <StatusBadge label={statusLabel} variant={statusToVariant(status)} />
      </div>

      <div className="mt-4 grid gap-2 sm:grid-cols-2">
        <div>
          <p className="text-xs text-muted-foreground">Criação</p>
          <p className="mt-1 text-sm font-medium">{createdLabel}</p>
        </div>
        <div>
          <p className="text-xs text-muted-foreground">Atualização</p>
          <p className="mt-1 text-sm font-medium">{updatedLabel}</p>
        </div>
      </div>

      {branchName ? (
        <div className="mt-3">
          <p className="text-xs text-muted-foreground">Filial vinculada</p>
          <p className="mt-1 text-sm font-medium">{branchName}</p>
        </div>
      ) : null}
    </div>
  );
}

