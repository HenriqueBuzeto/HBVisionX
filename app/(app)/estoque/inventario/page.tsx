"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Plus, RefreshCcw, Lock, Check, ShieldAlert, Search } from "lucide-react";
import { cn } from "@/lib/utils";

type InventorySession = {
  id: string;
  code: string;
  warehouseName: string;
  status: "draft" | "counting" | "recount_required" | "manager_review" | "approved" | "reconciled" | "canceled";
  scope: string;
  createdAt: string;
};

type CountItem = {
  sku: string;
  productName: string;
  expectedQty: number;
  count1?: number;
  count2?: number;
};

function formatDate(iso: string) {
  return new Date(iso).toLocaleDateString("pt-BR", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
  });
}

export default function InventarioPage() {
  const [loading, setLoading] = useState(false);
  const [sessions, setSessions] = useState<InventorySession[]>([]);

  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const [selectedSession, setSelectedSession] = useState<InventorySession | null>(null);
  const [openCreate, setOpenCreate] = useState(false);
  const [reconcileReason, setReconcileReason] = useState("");
  const [openReconcile, setOpenReconcile] = useState(false);

  // Form States
  const [warehouse, setWarehouse] = useState("Depósito Central");
  const [scope, setScope] = useState("Armações");

  const [countItems, setCountItems] = useState<CountItem[]>([
    { sku: "ARM-RAYBAN-5021", productName: "Armação Ray-Ban Clubmaster 5021", expectedQty: 100, count1: 98, count2: undefined },
    { sku: "ARM-OAKLEY-9011", productName: "Armação Oakley Holbrook 9011", expectedQty: 50, count1: 50, count2: undefined }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleCreate = () => {
    const nextSession: InventorySession = {
      id: Math.random().toString(),
      code: `INV-2026-0${sessions.length + 1}`,
      warehouseName: warehouse,
      scope,
      status: "draft",
      createdAt: new Date().toISOString()
    };

    setSessions(prev => [nextSession, ...prev]);
    toast.success("Inventário criado como Rascunho!");
    setOpenCreate(false);
  };

  const handleStartCounting = (id: string) => {
    setSessions(prev =>
      prev.map(s => (s.id === id ? { ...s, status: "counting" } : s))
    );
    toast.warning("Movimentações bloqueadas no escopo deste inventário!");
  };

  const handleConsolidate = () => {
    if (!reconcileReason.trim()) {
      toast.error("Insira o motivo justificável para o ajuste físico.");
      return;
    }

    setSessions(prev =>
      prev.map(s => (s.id === selectedSession?.id ? { ...s, status: "reconciled" } : s))
    );

    toast.success("Inventário conciliado atomicamente!");
    setOpenReconcile(false);
    setSelectedSession(null);
    setReconcileReason("");
  };

  const filteredSessions = useMemo(() => {
    return sessions.filter((s) => {
      if (statusFilter !== "all" && s.status !== statusFilter) return false;
      if (search && !s.code.toLowerCase().includes(search.toLowerCase())) return false;
      return true;
    });
  }, [sessions, search, statusFilter]);

  const stats = useMemo(() => {
    const active = sessions.filter(s => s.status === "counting" || s.status === "manager_review").length;
    const reconciled = sessions.filter(s => s.status === "reconciled").length;
    return { active, reconciled };
  }, [sessions]);

  const kpis: KpiItem[] = [
    {
      id: "inv-active",
      label: "Inventários Ativos",
      value: String(stats.active),
      trend: "neutral",
      comparisonLabel: "Bloqueando movimentações",
      comparisonValue: "Segurança"
    },
    {
      id: "inv-reconciled",
      label: "Conciliados",
      value: String(stats.reconciled),
      trend: "neutral",
      comparisonLabel: "Ajustados no histórico",
      comparisonValue: "Finalizados"
    }
  ];

  return (
    <>
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Inventários e Contagens"
            subtitle="Emissão de folhas de contagem cega, auditoria de divergências e ajustes de inventário."
            actions={
              <>
                <Button variant="outline" className="h-10" onClick={loadData}>
                  <RefreshCcw className="mr-2 h-4 w-4" />
                  Atualizar
                </Button>
                <Button
                  onClick={() => setOpenCreate(true)}
                  className="h-10 bg-primary text-primary-foreground hover:bg-primary/90"
                >
                  <Plus className="mr-2 h-4 w-4" />
                  Novo Inventário
                </Button>
              </>
            }
          />
        }
        statusCard={
          <div className="space-y-5">
            <div className="rounded-xl border border-border/50 bg-card p-4 shadow-sm flex flex-col gap-3 sm:flex-row sm:items-center">
              <div className="relative flex-1 max-w-md">
                <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                <Input
                  type="text"
                  placeholder="Buscar por código..."
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  className="pl-9 h-10 bg-background/50"
                />
              </div>
              <div className="flex sm:w-auto">
                <Select value={statusFilter} onValueChange={setStatusFilter}>
                  <SelectTrigger className="h-10 w-full sm:w-[180px] bg-background/50">
                    <SelectValue placeholder="Todos os Status" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="all">Todos os Status</SelectItem>
                    <SelectItem value="draft">Rascunho</SelectItem>
                    <SelectItem value="counting">Contagem</SelectItem>
                    <SelectItem value="manager_review">Revisão Gerencial</SelectItem>
                    <SelectItem value="reconciled">Conciliado</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </div>
            <section className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
              {kpis.map((item, i) => (
                <KpiCard key={item.id} item={item} compact index={i} />
              ))}
            </section>
          </div>
        }
      >
        <div className="relative min-h-[400px]">
          <RegistryListTable
            columns={[
              {
                key: "codigo",
                header: "Código",
                render: (row: InventorySession) => <span className="font-semibold text-foreground">{row.code}</span>
              },
              {
                key: "data",
                header: "Data",
                render: (row: InventorySession) => <span className="text-muted-foreground">{formatDate(row.createdAt)}</span>
              },
              {
                key: "deposito",
                header: "Depósito",
                render: (row: InventorySession) => <span className="text-muted-foreground">{row.warehouseName}</span>
              },
              {
                key: "escopo",
                header: "Escopo",
                render: (row: InventorySession) => <span className="text-muted-foreground">{row.scope}</span>
              },
              {
                key: "status",
                header: "Status",
                render: (row: InventorySession) => (
                  <span className={cn(
                    "px-2.5 py-0.5 rounded-full text-xs font-semibold",
                    row.status === "reconciled" && "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300",
                    row.status === "counting" && "bg-amber-500/15 text-amber-700 dark:text-amber-300",
                    row.status === "draft" && "bg-muted text-muted-foreground",
                    row.status === "manager_review" && "bg-cyan-500/15 text-cyan-700 dark:text-cyan-300"
                  )}>
                    {row.status === "reconciled" ? "Conciliado" : row.status === "counting" ? "Em Contagem" : row.status === "draft" ? "Rascunho" : "Em Revisão"}
                  </span>
                )
              }
            ]}
            data={filteredSessions}
            rowKey={(row) => row.id}
            isLoading={loading}
            onRowClick={(row) => setSelectedSession(row)}
            emptyMessage="Nenhum inventário encontrado."
          />
        </div>
      </RegistryPageLayout>

      {/* Drawer Substituição - Dialog for selected session */}
      {selectedSession && (
        <Dialog open={Boolean(selectedSession)} onOpenChange={(open) => !open && setSelectedSession(null)}>
          <DialogContent className="max-w-[700px] rounded-2xl p-0 overflow-hidden">
            <div className="relative border-b bg-card px-6 py-5">
              <DialogTitle className="text-xl font-bold">Inventário {selectedSession.code}</DialogTitle>
              <DialogDescription className="mt-1.5 text-sm text-muted-foreground">
                Auditoria e contagens cegas vinculadas ao depósito {selectedSession.warehouseName}.
              </DialogDescription>
            </div>
            
            <div className="px-6 py-5 space-y-4 max-h-[60vh] overflow-auto">
              {selectedSession.status === "counting" && (
                <div className="flex items-center gap-3 rounded-xl border border-rose-500/20 bg-rose-500/10 p-4 text-rose-600 dark:text-rose-400">
                  <ShieldAlert className="h-5 w-5 shrink-0" />
                  <p className="text-sm font-semibold">Movimentações de estoque bloqueadas neste depósito até a conclusão!</p>
                </div>
              )}

              <div className="rounded-xl border border-border bg-card p-4">
                <h4 className="mb-4 text-xs font-bold uppercase tracking-wider text-muted-foreground">Folha de Contagem Cega</h4>
                <div className="space-y-3">
                  {countItems.map((item, idx) => (
                    <div key={idx} className="flex flex-col gap-2 rounded-lg border border-border/50 bg-muted/20 p-3">
                      <div className="font-semibold text-foreground text-sm">{item.productName}</div>
                      <div className="flex items-center gap-4 text-xs text-muted-foreground">
                        <div>Contagem 1: <span className="font-medium text-foreground">{item.count1 !== undefined ? `${item.count1} un` : "Pendente"}</span></div>
                        {item.count1 !== item.expectedQty && (
                          <div className="font-semibold text-rose-500">Divergência Encontrada</div>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            </div>

            <div className="border-t bg-muted/30 px-6 py-4 flex items-center justify-end gap-2">
              <Button variant="ghost" onClick={() => setSelectedSession(null)}>Fechar</Button>
              {selectedSession.status === "draft" && (
                <Button onClick={() => { handleStartCounting(selectedSession.id); setSelectedSession(null); }} className="bg-cyan-500 hover:bg-cyan-600 text-white gap-2">
                  <Lock className="h-4 w-4" /> Iniciar Contagem
                </Button>
              )}
              {selectedSession.status === "counting" && (
                <Button onClick={() => {
                  setSessions(prev => prev.map(s => s.id === selectedSession.id ? { ...s, status: "manager_review" } : s));
                  setSelectedSession(null);
                  toast.success("Contagens enviadas para revisão.");
                }} className="bg-amber-500 hover:bg-amber-600 text-white">
                  Finalizar Contagens
                </Button>
              )}
              {selectedSession.status === "manager_review" && (
                <Button onClick={() => { setOpenReconcile(true); }} className="bg-emerald-500 hover:bg-emerald-600 text-white gap-2">
                  <Check className="h-4 w-4" /> Conciliar Divergências
                </Button>
              )}
            </div>
          </DialogContent>
        </Dialog>
      )}

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-[95vw] lg:max-w-6xl w-[95vw] h-[85vh] flex flex-col p-0 overflow-hidden bg-background">
            <DialogHeader className="px-6 py-4 border-b shrink-0 bg-muted/30">
              <DialogTitle className="text-xl">Novo Inventário</DialogTitle>
              <DialogDescription>Inicie um processo de contagem cega para depósitos ou grupos.</DialogDescription>
            </DialogHeader>

            <div className="flex-1 overflow-auto p-6 flex flex-col space-y-4">
              <div className="grid gap-4 py-2 sm:grid-cols-2 lg:grid-cols-4">
                <div className="space-y-1.5">
                  <label className="text-xs font-medium text-foreground">Depósito</label>
                  <Input className="h-10 bg-background" value={warehouse} onChange={(e) => setWarehouse(e.target.value)} />
                </div>
                <div className="space-y-1.5 lg:col-span-3">
                  <label className="text-xs font-medium text-foreground">Escopo / Grupo</label>
                  <Input className="h-10 bg-background" value={scope} onChange={(e) => setScope(e.target.value)} placeholder="Ex.: Armações Ray-Ban" />
                </div>
              </div>
              
              <div className="rounded-md border border-dashed flex-1 flex flex-col justify-center items-center p-8 text-center text-muted-foreground bg-muted/5">
                <div className="bg-primary/10 p-4 rounded-full mb-4">
                  <Plus className="h-8 w-8 text-primary" />
                </div>
                <p className="font-medium text-foreground">Definição de Escopo</p>
                <p className="mt-2 text-sm max-w-md">Nesta etapa inicial você define o escopo do inventário. Após a criação do rascunho, a equipe poderá lançar as contagens parciais de forma independente.</p>
              </div>
            </div>

            <div className="p-6 border-t shrink-0 flex items-center justify-between bg-muted/10">
              <div>
                <span className="text-muted-foreground text-sm">Resumo</span>
                <div className="text-lg font-bold text-foreground mt-0.5">Novo Rascunho</div>
              </div>
              <div className="flex items-center gap-2">
                <Button variant="outline" onClick={() => setOpenCreate(false)}>Cancelar</Button>
                <Button onClick={handleCreate} disabled={!warehouse || !scope}>Criar Rascunho</Button>
              </div>
            </div>
          </DialogContent>
        </Dialog>
      )}

      {/* Dialog: Reconcile / Adjust */}
      {openReconcile && (
        <Dialog open={openReconcile} onOpenChange={setOpenReconcile}>
          <DialogContent className="sm:max-w-md rounded-2xl">
            <DialogHeader>
              <DialogTitle>Conciliar & Ajustar Estoque</DialogTitle>
              <DialogDescription>Justificativa obrigatória para efetivação das diferenças no saldo físico.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-4 py-2">
              <div className="space-y-1.5">
                <label className="text-sm font-medium text-muted-foreground">Motivo do Ajuste</label>
                <Input className="h-10" value={reconcileReason} onChange={(e) => setReconcileReason(e.target.value)} placeholder="Ex.: Quebras de transporte confirmadas..." />
              </div>
            </div>

            <DialogFooter className="mt-2 gap-2">
              <Button variant="outline" onClick={() => setOpenReconcile(false)}>Cancelar</Button>
              <Button onClick={handleConsolidate} className="bg-emerald-500 hover:bg-emerald-600 text-white">Confirmar Ajuste</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </>
  );
}
