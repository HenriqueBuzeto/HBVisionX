"use client";

import { useEffect, useMemo, useState } from "react";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { can } from "@/features/registry/security/policyEngine";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { toast } from "sonner";

type Group = {
  id: string;
  status: string;
  type: string;
  hierarchyLevel: number;
  isSystem: boolean;
  requiresApprovalForSensitiveActions: boolean;
  inheritsProfileId?: string | null;
  name: string;
  description?: string;
  updatedAt: string;
};

export default function AdminPerfisPage() {
  const auth = useMockAuthContext();

  const [loading, setLoading] = useState(false);
  const [items, setItems] = useState<Group[]>([]);

  const access = useMemo(() => {
    return can(auth, "admin.profiles.manage");
  }, [auth]);

  async function load() {
    setLoading(true);
    try {
      const res = await fetch("/api/admin/groups");
      const body = await res.json().catch(() => ({}));
      if (!res.ok) throw new Error(body?.message ?? "Falha ao carregar grupos");
      const data = body as { items?: Group[] };
      setItems(data.items ?? []);
    } catch (e: any) {
      setItems([]);
      toast.error("Falha ao carregar grupos", { description: e?.message ?? "Erro" });
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    if (!access.allowed) return;
    load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [access.allowed]);

  async function handleCreate() {
    const name = window.prompt("Nome do grupo");
    if (!name) return;
    try {
      const res = await fetch("/api/admin/groups", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ name })
      });
      const body = await res.json().catch(() => ({}));
      if (!res.ok) {
        toast.error("Falha ao criar grupo", { description: body?.message ?? "Erro" });
        return;
      }
      toast.success("Grupo criado");
      await load();
    } catch (e: any) {
      toast.error("Falha ao criar grupo", { description: e?.message ?? "Erro" });
    }
  }

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Grupos de Usuários"
          subtitle="Gerencie grupos (perfis/cargos) e seu ciclo de vida."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Grupos" }]}
        />
      }
    >
      {!access.allowed ? (
        <div className="card-premium rounded-[18px] p-6 text-sm text-muted-foreground">
          Acesso restrito: {access.reason ?? "sem permissão"}.
        </div>
      ) : (
        <div className="space-y-4">
          <div className="flex items-center justify-end">
            <Button onClick={handleCreate} className="rounded-full">
              Novo grupo
            </Button>
          </div>

          <div className="card-premium rounded-[18px] overflow-hidden">
            <div className="border-b border-border/60 px-6 py-4">
              <div className="text-[13px] text-muted-foreground">
                Grupos custom e de sistema. Em seguida: duplicar, inativar, edição e gerenciamento de permissões.
              </div>
            </div>

            {loading ? (
              <div className="p-6 space-y-3">
                {Array.from({ length: 6 }).map((_, i) => (
                  <Skeleton key={i} className="h-10 w-full rounded-xl" />
                ))}
              </div>
            ) : items.length === 0 ? (
              <div className="p-6 text-sm text-muted-foreground">Nenhum grupo cadastrado.</div>
            ) : (
              <div className="overflow-auto">
                <table className="w-full text-sm">
                  <thead className="text-[12px] text-muted-foreground">
                    <tr className="border-b border-border/60">
                      <th className="px-6 py-3 text-left font-medium">Nome</th>
                      <th className="px-6 py-3 text-left font-medium">Tipo</th>
                      <th className="px-6 py-3 text-left font-medium">Status</th>
                      <th className="px-6 py-3 text-left font-medium">Nível</th>
                      <th className="px-6 py-3 text-left font-medium">Atualizado</th>
                    </tr>
                  </thead>
                  <tbody>
                    {items.map((p) => (
                      <tr key={p.id} className="border-b border-border/40 hover:bg-muted/30">
                        <td className="px-6 py-3">
                          <div className="font-medium text-foreground">{p.name}</div>
                          {p.description ? (
                            <div className="text-[12px] text-muted-foreground truncate">{p.description}</div>
                          ) : null}
                        </td>
                        <td className="px-6 py-3 whitespace-nowrap">{p.isSystem ? "Sistema" : "Custom"} · {p.type}</td>
                        <td className="px-6 py-3 whitespace-nowrap">{p.status}</td>
                        <td className="px-6 py-3 whitespace-nowrap">{p.hierarchyLevel ?? 0}</td>
                        <td className="px-6 py-3 whitespace-nowrap">
                          {p.updatedAt ? new Date(p.updatedAt).toLocaleString("pt-BR") : "—"}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}
    </RegistryPageLayout>
  );
}
