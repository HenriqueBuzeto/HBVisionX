"use client";

import { useEffect, useMemo, useState } from "react";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { can } from "@/features/registry/security/policyEngine";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { toast } from "sonner";
import { apiFetchList } from "@/lib/apiFetch";

type AuditEvent = {
  id: string;
  occurredAt: string;
  actorUserId?: string | null;
  actorName?: string | null;
  actorEmail?: string | null;
  action: string;
  entityType?: string | null;
  entityId?: string | null;
  metadata?: string | null;
};

type PermissionChange = {
  id: string;
  occurredAt: string;
  actorUserId?: string | null;
  actorName?: string | null;
  actorEmail?: string | null;
  targetUserId?: string | null;
  targetProfileId?: string | null;
  action: string;
  reason?: string | null;
  before?: string | null;
  after?: string | null;
};

function safeJsonPretty(value: string | null | undefined) {
  if (!value) return "";
  try {
    const obj = JSON.parse(value);
    return JSON.stringify(obj, null, 2);
  } catch {
    return value;
  }
}

export default function AdminAuditoriaPage() {
  const auth = useMockAuthContext();

  const [loading, setLoading] = useState(false);
  const [tab, setTab] = useState("events");
  const [query, setQuery] = useState("");
  const [action, setAction] = useState("");
  const [actorUserId, setActorUserId] = useState("");
  const [events, setEvents] = useState<AuditEvent[]>([]);
  const [changes, setChanges] = useState<PermissionChange[]>([]);
  const [openDetails, setOpenDetails] = useState(false);
  const [detailsTitle, setDetailsTitle] = useState("");
  const [detailsBody, setDetailsBody] = useState("");

  const access = useMemo(() => {
    return can(auth, "admin.audit.view");
  }, [auth]);

  useEffect(() => {
    if (!access.allowed) return;

    let cancelled = false;
    async function load() {
      setLoading(true);
      try {
        const base = tab === "events" ? "/api/admin/audit" : "/api/admin/permission-changes";

        const data = await apiFetchList<any>(base, {
          query: {
            pageSize: 200,
            ...(tab === "events" && query.trim() ? { q: query.trim() } : {}),
            ...(action.trim() ? { action: action.trim() } : {}),
            ...(actorUserId.trim() ? { actorUserId: actorUserId.trim() } : {})
          }
        });

        const items = data.items ?? [];

        if (cancelled) return;
        if (tab === "events") setEvents(items as AuditEvent[]);
        else setChanges(items as PermissionChange[]);
      } catch (e: any) {
        if (cancelled) return;
        if (tab === "events") setEvents([]);
        else setChanges([]);
        toast.error("Falha ao carregar", { description: e?.message ?? "Erro" });
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();
    return () => {
      cancelled = true;
    };
  }, [access.allowed, tab, query, action, actorUserId]);

  function openJson(title: string, json: string) {
    setDetailsTitle(title);
    setDetailsBody(json);
    setOpenDetails(true);
  }

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Auditoria"
          subtitle="Rastreabilidade de ações sensíveis e mudanças críticas."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Auditoria" }]}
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
              <div className="w-full sm:w-[300px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Buscar</div>
                <Input
                  value={query}
                  onChange={(e) => setQuery(e.target.value)}
                  placeholder="action, entityType, metadata..."
                  className="mt-2 h-9 rounded-xl"
                  disabled={tab !== "events"}
                />
              </div>
              <div className="w-full sm:w-[240px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Action</div>
                <Input value={action} onChange={(e) => setAction(e.target.value)} className="mt-2 h-9 rounded-xl" placeholder="GROUP_PERMISSIONS_SET" />
              </div>
              <div className="w-full sm:w-[240px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">ActorUserId</div>
                <Input value={actorUserId} onChange={(e) => setActorUserId(e.target.value)} className="mt-2 h-9 rounded-xl" placeholder="GUID" />
              </div>
              <div className="ml-auto flex items-center gap-2">
                <Button variant="outline" className="rounded-full" onClick={() => { setQuery(""); setAction(""); setActorUserId(""); }}>
                  Limpar
                </Button>
              </div>
            </div>
          </div>

          <Tabs value={tab} onValueChange={setTab} className="card-premium rounded-[18px] p-5">
            <TabsList>
              <TabsTrigger value="events">Eventos</TabsTrigger>
              <TabsTrigger value="changes">Mudanças de permissão</TabsTrigger>
            </TabsList>

            <TabsContent value="events" className="mt-4">
              <div className="rounded-2xl border border-border/60 bg-card/40 overflow-hidden">
                <div className="border-b border-border/60 px-4 py-3">
                  <div className="text-[13px] text-muted-foreground">Eventos recentes do tenant (até 200).</div>
                </div>
                {loading ? (
                  <div className="p-6 space-y-3">
                    {Array.from({ length: 8 }).map((_, i) => (
                      <Skeleton key={i} className="h-10 w-full rounded-xl" />
                    ))}
                  </div>
                ) : events.length === 0 ? (
                  <div className="p-6 text-sm text-muted-foreground">Nenhum evento encontrado.</div>
                ) : (
                  <div className="overflow-auto">
                    <table className="w-full text-sm">
                      <thead className="text-[12px] text-muted-foreground">
                        <tr className="border-b border-border/60">
                          <th className="px-6 py-3 text-left font-medium">Data/hora</th>
                          <th className="px-6 py-3 text-left font-medium">Ator</th>
                          <th className="px-6 py-3 text-left font-medium">Ação</th>
                          <th className="px-6 py-3 text-left font-medium">Entidade</th>
                          <th className="px-6 py-3 text-left font-medium">Detalhes</th>
                        </tr>
                      </thead>
                      <tbody>
                        {events.map((e) => (
                          <tr key={e.id} className="border-b border-border/40 hover:bg-muted/30">
                            <td className="px-6 py-3 whitespace-nowrap">{new Date(e.occurredAt).toLocaleString("pt-BR")}</td>
                            <td className="px-6 py-3 min-w-[260px]">
                              <div className="font-medium text-foreground truncate">{e.actorName ?? "Sistema"}</div>
                              <div className="text-[12px] text-muted-foreground truncate">{e.actorEmail ?? e.actorUserId ?? "—"}</div>
                            </td>
                            <td className="px-6 py-3 whitespace-nowrap">
                              <div className="font-medium text-foreground">{e.action}</div>
                            </td>
                            <td className="px-6 py-3 whitespace-nowrap">
                              <div className="font-medium text-foreground">{e.entityType ?? "—"}</div>
                              <div className="text-[12px] text-muted-foreground truncate">{e.entityId ?? ""}</div>
                            </td>
                            <td className="px-6 py-3 whitespace-nowrap">
                              <Button
                                variant="outline"
                                size="sm"
                                className="rounded-full"
                                onClick={() => openJson("Metadata", safeJsonPretty(e.metadata))}
                                disabled={!e.metadata}
                              >
                                Ver JSON
                              </Button>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </div>
            </TabsContent>

            <TabsContent value="changes" className="mt-4">
              <div className="rounded-2xl border border-border/60 bg-card/40 overflow-hidden">
                <div className="border-b border-border/60 px-4 py-3">
                  <div className="text-[13px] text-muted-foreground">Histórico de mudanças críticas (permission_change_logs).</div>
                </div>
                {loading ? (
                  <div className="p-6 space-y-3">
                    {Array.from({ length: 8 }).map((_, i) => (
                      <Skeleton key={i} className="h-10 w-full rounded-xl" />
                    ))}
                  </div>
                ) : changes.length === 0 ? (
                  <div className="p-6 text-sm text-muted-foreground">Nenhuma mudança encontrada.</div>
                ) : (
                  <div className="overflow-auto">
                    <table className="w-full text-sm">
                      <thead className="text-[12px] text-muted-foreground">
                        <tr className="border-b border-border/60">
                          <th className="px-6 py-3 text-left font-medium">Data/hora</th>
                          <th className="px-6 py-3 text-left font-medium">Ator</th>
                          <th className="px-6 py-3 text-left font-medium">Ação</th>
                          <th className="px-6 py-3 text-left font-medium">Alvo</th>
                          <th className="px-6 py-3 text-left font-medium">Diff</th>
                        </tr>
                      </thead>
                      <tbody>
                        {changes.map((c) => (
                          <tr key={c.id} className="border-b border-border/40 hover:bg-muted/30">
                            <td className="px-6 py-3 whitespace-nowrap">{new Date(c.occurredAt).toLocaleString("pt-BR")}</td>
                            <td className="px-6 py-3 min-w-[260px]">
                              <div className="font-medium text-foreground truncate">{c.actorName ?? "Sistema"}</div>
                              <div className="text-[12px] text-muted-foreground truncate">{c.actorEmail ?? c.actorUserId ?? "—"}</div>
                            </td>
                            <td className="px-6 py-3 whitespace-nowrap">
                              <div className="font-medium text-foreground">{c.action}</div>
                              {c.reason ? <div className="text-[12px] text-muted-foreground truncate">{c.reason}</div> : null}
                            </td>
                            <td className="px-6 py-3 whitespace-nowrap">
                              <div className="text-[12px] text-muted-foreground truncate">
                                {c.targetProfileId ? `group:${c.targetProfileId}` : c.targetUserId ? `user:${c.targetUserId}` : "—"}
                              </div>
                            </td>
                            <td className="px-6 py-3 whitespace-nowrap">
                              <div className="flex items-center gap-2">
                                <Button
                                  variant="outline"
                                  size="sm"
                                  className="rounded-full"
                                  onClick={() => openJson("Before", safeJsonPretty(c.before))}
                                  disabled={!c.before}
                                >
                                  Before
                                </Button>
                                <Button
                                  variant="outline"
                                  size="sm"
                                  className="rounded-full"
                                  onClick={() => openJson("After", safeJsonPretty(c.after))}
                                  disabled={!c.after}
                                >
                                  After
                                </Button>
                              </div>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </div>
            </TabsContent>
          </Tabs>

          <Dialog open={openDetails} onOpenChange={setOpenDetails}>
            <DialogContent className="sm:max-w-3xl">
              <DialogHeader>
                <DialogTitle>{detailsTitle}</DialogTitle>
                <DialogDescription>Conteúdo em JSON (somente leitura).</DialogDescription>
              </DialogHeader>
              <pre className="max-h-[60vh] overflow-auto rounded-xl bg-muted/40 p-4 text-xs">
                {detailsBody || "—"}
              </pre>
              <DialogFooter>
                <Button variant="outline" onClick={() => setOpenDetails(false)}>
                  Fechar
                </Button>
              </DialogFooter>
            </DialogContent>
          </Dialog>
        </div>
      )}
    </RegistryPageLayout>
  );
}
