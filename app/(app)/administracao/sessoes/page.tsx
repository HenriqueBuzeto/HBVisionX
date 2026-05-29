"use client";

import { useEffect, useMemo, useState } from "react";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { can } from "@/features/registry/security/policyEngine";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { toast } from "sonner";
import { apiFetchAction, apiFetchList } from "@/lib/apiFetch";

type SessionItem = {
  id: string;
  userId: string;
  userName: string;
  userEmail: string;
  createdAt: string;
  lastSeenAt: string;
  revokedAt?: string | null;
  ip?: string | null;
  userAgent?: string | null;
  deviceName?: string | null;
  refreshTokenId?: string | null;
};

export default function AdminSessoesPage() {
  const auth = useMockAuthContext();

  const access = useMemo(() => {
    return can(auth, "admin.sessions.manage");
  }, [auth]);

  const [loading, setLoading] = useState(false);
  const [items, setItems] = useState<SessionItem[]>([]);

  const [userId, setUserId] = useState("");
  const [includeRevoked, setIncludeRevoked] = useState(false);

  const [openRevoke, setOpenRevoke] = useState(false);
  const [revokeId, setRevokeId] = useState<string | null>(null);
  const [revokeReason, setRevokeReason] = useState("");
  const [revoking, setRevoking] = useState(false);

  async function load() {
    setLoading(true);
    try {
      const data = await apiFetchList<SessionItem>("/api/admin/sessions", {
        query: {
          pageSize: 200,
          ...(userId.trim() ? { userId: userId.trim() } : {}),
          ...(includeRevoked ? { includeRevoked: true } : {})
        }
      });

      setItems(data.items ?? []);
    } catch (e: any) {
      setItems([]);
      toast.error("Falha ao carregar", { description: e?.message ?? "Erro" });
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    if (!access.allowed) return;
    let cancelled = false;
    (async () => {
      if (cancelled) return;
      await load();
    })();
    return () => {
      cancelled = true;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [access.allowed]);

  function openRevokeDialog(id: string) {
    setRevokeId(id);
    setRevokeReason("");
    setOpenRevoke(true);
  }

  async function revoke() {
    if (!revokeId) return;
    setRevoking(true);
    try {
      await apiFetchAction<any>(`/api/admin/sessions/${revokeId}/revoke`, {
        method: "POST",
        body: { reason: revokeReason.trim() ? revokeReason.trim() : undefined }
      });

      toast.success("Sessão encerrada");
      setOpenRevoke(false);
      await load();
    } catch (e: any) {
      toast.error("Falha ao encerrar", { description: e?.message ?? "Erro" });
    } finally {
      setRevoking(false);
    }
  }

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Sessões"
          subtitle="Monitore dispositivos e encerre acessos ativos quando necessário."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Sessões" }]}
        />
      }
    >
      {!access.allowed ? (
        <div className="card-premium rounded-[18px] p-6 text-sm text-muted-foreground">
          Acesso restrito: {access.reason ?? "sem permissão"}.
        </div>
      ) : (
        <div className="space-y-4">
          <div className="card-premium rounded-[18px] p-5">
            <div className="flex flex-wrap items-end gap-3">
              <div className="w-full sm:w-[340px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">UserId</div>
                <Input
                  value={userId}
                  onChange={(e) => setUserId(e.target.value)}
                  placeholder="Filtrar por GUID do usuário"
                  className="mt-2 h-9 rounded-xl"
                />
              </div>
              <label className="flex items-center gap-3 rounded-xl border border-border/60 bg-card/40 px-4 py-2.5">
                <input type="checkbox" checked={includeRevoked} onChange={(e) => setIncludeRevoked(e.target.checked)} />
                <div>
                  <div className="text-sm font-medium">Incluir revogadas</div>
                  <div className="text-[12px] text-muted-foreground">Mostra sessões encerradas.</div>
                </div>
              </label>
              <div className="ml-auto flex items-center gap-2">
                <Button variant="outline" className="rounded-full" onClick={() => { setUserId(""); setIncludeRevoked(false); }}>
                  Limpar
                </Button>
                <Button className="rounded-full" onClick={load}>
                  Atualizar
                </Button>
              </div>
            </div>
          </div>

          <div className="card-premium rounded-[18px] overflow-hidden">
            <div className="border-b border-border/60 px-6 py-4">
              <div className="text-[13px] text-muted-foreground">Sessões recentes (até 200 por filtro).</div>
            </div>

            {loading ? (
              <div className="p-6 space-y-3">
                {Array.from({ length: 8 }).map((_, i) => (
                  <Skeleton key={i} className="h-10 w-full rounded-xl" />
                ))}
              </div>
            ) : items.length === 0 ? (
              <div className="p-6 text-sm text-muted-foreground">Nenhuma sessão encontrada.</div>
            ) : (
              <div className="overflow-auto">
                <table className="w-full text-sm">
                  <thead className="text-[12px] text-muted-foreground">
                    <tr className="border-b border-border/60">
                      <th className="px-6 py-3 text-left font-medium">Usuário</th>
                      <th className="px-6 py-3 text-left font-medium">Dispositivo</th>
                      <th className="px-6 py-3 text-left font-medium">Última atividade</th>
                      <th className="px-6 py-3 text-left font-medium">Status</th>
                      <th className="px-6 py-3 text-left font-medium">Ações</th>
                    </tr>
                  </thead>
                  <tbody>
                    {items.map((s) => {
                      const revoked = Boolean(s.revokedAt);
                      return (
                        <tr key={s.id} className="border-b border-border/40 hover:bg-muted/30">
                          <td className="px-6 py-3 min-w-[280px]">
                            <div className="font-medium text-foreground truncate">{s.userName}</div>
                            <div className="text-[12px] text-muted-foreground truncate">{s.userEmail}</div>
                            <div className="text-[12px] text-muted-foreground truncate">{s.userId}</div>
                          </td>
                          <td className="px-6 py-3 min-w-[260px]">
                            <div className="font-medium text-foreground truncate">{s.deviceName ?? "—"}</div>
                            <div className="text-[12px] text-muted-foreground truncate">{s.ip ?? "—"}</div>
                            <div className="text-[12px] text-muted-foreground truncate">{s.userAgent ?? ""}</div>
                          </td>
                          <td className="px-6 py-3 whitespace-nowrap">{new Date(s.lastSeenAt).toLocaleString("pt-BR")}</td>
                          <td className="px-6 py-3 whitespace-nowrap">
                            {revoked ? (
                              <span className="text-[12px] font-semibold text-muted-foreground">Revogada</span>
                            ) : (
                              <span className="text-[12px] font-semibold text-emerald-300">Ativa</span>
                            )}
                          </td>
                          <td className="px-6 py-3 whitespace-nowrap">
                            <Button
                              variant="outline"
                              size="sm"
                              className="rounded-full"
                              onClick={() => openRevokeDialog(s.id)}
                              disabled={revoked}
                            >
                              Encerrar
                            </Button>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <Dialog open={openRevoke} onOpenChange={setOpenRevoke}>
            <DialogContent className="sm:max-w-lg">
              <DialogHeader>
                <DialogTitle>Encerrar sessão</DialogTitle>
                <DialogDescription>Revoga a sessão e, se houver, o refresh token vinculado.</DialogDescription>
              </DialogHeader>

              <div className="space-y-2">
                <div className="text-sm font-medium">Motivo (opcional)</div>
                <Input value={revokeReason} onChange={(e) => setRevokeReason(e.target.value)} placeholder="Ex.: Dispositivo perdido" className="h-9 rounded-xl" />
              </div>

              <DialogFooter>
                <Button variant="outline" onClick={() => setOpenRevoke(false)} disabled={revoking}>
                  Cancelar
                </Button>
                <Button onClick={revoke} disabled={revoking}>
                  {revoking ? "Encerrando..." : "Encerrar"}
                </Button>
              </DialogFooter>
            </DialogContent>
          </Dialog>
        </div>
      )}
    </RegistryPageLayout>
  );
}
