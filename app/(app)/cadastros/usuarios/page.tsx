"use client";

import { useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistryFiltersBar } from "@/components/registry/RegistryFiltersBar";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { useGroups, useUsers } from "@/features/admin/rbac/hooks";

function displayName(u: { firstName?: string | null; lastName?: string | null; email: string }) {
  const full = `${u.firstName ?? ""} ${u.lastName ?? ""}`.trim();
  return full || u.email;
}

export default function CadastrosUsuariosPage() {
  const router = useRouter();
  const [q, setQ] = useState("");
  const users = useUsers({ q: q.trim() ? q.trim() : undefined, pageSize: 200 });
  const groups = useGroups({ pageSize: 200 });

  const rows = (users.data?.items ?? []) as Array<any>;

  const groupMap = useMemo(() => {
    const map = new Map<string, string>();
    for (const g of (groups.data?.items ?? []) as any[]) {
      map.set(String(g.id), String(g.name ?? g.id));
    }
    return map;
  }, [groups.data?.items]);

  const columns = useMemo(() => {
    return [
      {
        key: "code",
        header: "ID",
        render: (row: any) => String(row.internalCode ?? row.__displayCode ?? "—")
      },
      {
        key: "name",
        header: "Usuário",
        render: (row: any) => (
          <div>
            <div className="font-medium text-foreground">{displayName(row)}</div>
            <div className="text-[12px] text-muted-foreground truncate">{row.email}</div>
          </div>
        )
      },
      {
        key: "groups",
        header: "Grupos",
        render: (row: any) => {
          const ids = (row.profileIds ?? []) as string[];
          if (!ids.length) return <span className="text-muted-foreground">—</span>;
          const labels = ids.map((id) => groupMap.get(String(id)) ?? String(id));
          return <span className="text-muted-foreground">{labels.slice(0, 2).join(", ")}{labels.length > 2 ? ` +${labels.length - 2}` : ""}</span>;
        }
      },
      {
        key: "status",
        header: "Status",
        render: (row: any) => row.status ?? "—"
      }
    ];
  }, [groupMap]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Usuários"
          subtitle="Vendedores e usuários de acesso · perfis e permissões."
          actions={
            <RegistryActionsBar
              onBack={() => router.push("/dashboard")}
              onNew={() => router.push("/administracao/usuarios-perfis")}
            />
          }
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Cadastros", href: "#" }, { label: "Usuários" }]}
        />
      }
    >
      <div className="space-y-4">
        <RegistryFiltersBar>
          <div className="flex flex-wrap items-end gap-3">
            <div className="min-w-[260px] flex-1">
              <Input value={q} placeholder="Buscar por email ou nome..." onChange={(e) => setQ(e.target.value)} />
            </div>
            <Button variant="outline" onClick={() => setQ("")} disabled={!q.trim()}>
              Limpar
            </Button>
          </div>
        </RegistryFiltersBar>

        {users.error ? (
          <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
            {users.error?.message ?? "Erro ao carregar"}
          </div>
        ) : null}

        <RegistryListTable
          columns={columns as any}
          data={rows.map((r, idx) => ({ ...r, __displayCode: idx + 1 }))}
          rowKey={(r) => String((r as any).id)}
          isLoading={users.loading || groups.loading}
          onRowClick={(row) => router.push(`/cadastros/usuarios/${encodeURIComponent(String((row as any).id))}`)}
          rowActions={(row) => [
            {
              id: "view",
              label: "Detalhe",
              variant: "outline",
              onClick: () => router.push(`/cadastros/usuarios/${encodeURIComponent(String((row as any).id))}`)
            },
            {
              id: "edit",
              label: "Editar",
              variant: "outline",
              onClick: () => router.push(`/cadastros/usuarios/${encodeURIComponent(String((row as any).id))}/editar`)
            }
          ]}
        />

        <div className="text-xs text-muted-foreground">
          Para criar usuários e gerenciar permissões avançadas, use Administração → Usuários.
        </div>
      </div>
    </RegistryPageLayout>
  );
}
