"use client";

import { useState, useEffect, useMemo } from "react";
import { format } from "date-fns";
import { toast } from "sonner";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "@/components/ui/dialog";
import { RefreshCcw, ArrowRightLeft, ShieldAlert, FileText, ShoppingCart, Activity, Search } from "lucide-react";
import { cn } from "@/lib/utils";

type AuditItem = {
  id: string;
  movementId: string;
  date: string;
  operationType: string;
  productName: string;
  variantName: string | null;
  branchName: string;
  physicalBefore: number;
  physicalDelta: number;
  physicalAfter: number;
  referenceType: string;
  documentNumber: string;
  userName: string;
};

export default function AuditoriaPage() {
  const [loading, setLoading] = useState(false);
  const [items, setItems] = useState<AuditItem[]>([]);
  const [search, setSearch] = useState("");
  const [operationFilter, setOperationFilter] = useState("all");
  const [selectedItem, setSelectedItem] = useState<AuditItem | null>(null);

  const fetchAudit = async () => {
    setLoading(true);
    try {
      // Stub fetch, wait for backend connection in real scenario
      const res = await fetch("/api/stock-audit/operational");
      if (res.ok) {
        const data = await res.json();
        setItems(data.items || []);
      } else {
        setItems([]);
      }
    } catch (e) {
      toast.error("Erro ao carregar auditoria");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchAudit();
  }, []);

  const filteredItems = useMemo(() => {
    return items.filter((item) => {
      if (operationFilter !== "all" && !item.operationType.includes(operationFilter)) return false;
      if (search && !item.documentNumber.toLowerCase().includes(search.toLowerCase()) && !item.productName.toLowerCase().includes(search.toLowerCase())) return false;
      return true;
    });
  }, [items, search, operationFilter]);

  const kpis: KpiItem[] = useMemo(() => {
    const totalOps = items.length;
    const inventoryOps = items.filter(i => i.operationType.includes("INVENTORY")).length;
    const salesOps = items.filter(i => i.operationType.includes("SALE")).length;

    return [
      {
        id: "total-ops",
        label: "Total de Operações",
        value: String(totalOps),
        trend: "neutral",
        comparisonLabel: "Filtro atual",
        comparisonValue: "Registros de log"
      },
      {
        id: "inv-ops",
        label: "Ajustes e Inventários",
        value: String(inventoryOps),
        trend: "neutral",
        comparisonLabel: "Alterações manuais",
        comparisonValue: "Atenção"
      },
      {
        id: "sale-ops",
        label: "Saídas por Venda",
        value: String(salesOps),
        trend: "positive",
        comparisonLabel: "Fluxo PDV",
        comparisonValue: "Automático"
      }
    ];
  }, [items]);

  const getOperationIcon = (type: string) => {
    if (type.includes("INVENTORY")) return <ShieldAlert className="w-4 h-4 text-purple-500" />;
    if (type.includes("SALE")) return <ShoppingCart className="w-4 h-4 text-emerald-500" />;
    if (type.includes("TRANSFER")) return <ArrowRightLeft className="w-4 h-4 text-blue-500" />;
    if (type.includes("ADJUSTMENT")) return <Activity className="w-4 h-4 text-amber-500" />;
    return <FileText className="w-4 h-4 text-zinc-500" />;
  };

  return (
    <>
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Auditoria Operacional"
            subtitle="Trilha imutável de todas as movimentações e operações que impactam o saldo físico do estoque."
            actions={
              <Button variant="outline" className="h-10" onClick={fetchAudit}>
                <RefreshCcw className="mr-2 h-4 w-4" />
                Atualizar
              </Button>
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
                  placeholder="Buscar por produto ou documento..."
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  className="pl-9 h-10 bg-background/50"
                />
              </div>
              <div className="flex sm:w-auto">
                <Select value={operationFilter} onValueChange={setOperationFilter}>
                  <SelectTrigger className="h-10 w-full sm:w-[220px] bg-background/50">
                    <SelectValue placeholder="Todas as Operações" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="all">Todas as Operações</SelectItem>
                    <SelectItem value="INVENTORY">Ajustes & Inventários</SelectItem>
                    <SelectItem value="SALE">Vendas (PDV)</SelectItem>
                    <SelectItem value="TRANSFER">Transferências</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </div>
            <section className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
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
                key: "data",
                header: "Data/Hora",
                render: (row: AuditItem) => (
                  <div className="flex flex-col">
                    <span className="font-semibold text-foreground">{format(new Date(row.date), "dd/MM/yyyy")}</span>
                    <span className="text-xs text-muted-foreground">{format(new Date(row.date), "HH:mm:ss")}</span>
                  </div>
                )
              },
              {
                key: "produto",
                header: "Produto",
                render: (row: AuditItem) => (
                  <div className="flex flex-col">
                    <span className="font-semibold text-foreground">{row.productName}</span>
                    {row.variantName && <span className="text-xs text-muted-foreground">{row.variantName}</span>}
                  </div>
                )
              },
              {
                key: "operacao",
                header: "Operação",
                render: (row: AuditItem) => (
                  <div className="flex items-center gap-2">
                    {getOperationIcon(row.operationType)}
                    <span className="text-xs font-semibold uppercase tracking-wide">{row.referenceType || "Avulso"}</span>
                  </div>
                )
              },
              {
                key: "movimentacao",
                header: "Movimentação (Físico)",
                render: (row: AuditItem) => (
                  <div className="flex items-center gap-2 font-mono text-sm">
                    <span className="text-muted-foreground">{row.physicalBefore}</span>
                    <ArrowRightLeft className="w-3 h-3 text-muted-foreground/50" />
                    <span className={cn(
                      "font-bold px-1.5 py-0.5 rounded",
                      row.physicalDelta > 0 ? "bg-emerald-500/10 text-emerald-500" : row.physicalDelta < 0 ? "bg-rose-500/10 text-rose-500" : "bg-muted text-muted-foreground"
                    )}>
                      {row.physicalDelta > 0 ? "+" : ""}{row.physicalDelta}
                    </span>
                    <ArrowRightLeft className="w-3 h-3 text-muted-foreground/50" />
                    <span className="font-bold text-foreground">{row.physicalAfter}</span>
                  </div>
                )
              },
              {
                key: "usuario",
                header: "Responsável",
                render: (row: AuditItem) => <span className="text-muted-foreground text-xs font-medium">{row.userName}</span>
              }
            ]}
            data={filteredItems}
            rowKey={(row) => row.id}
            isLoading={loading}
            onRowClick={(row) => setSelectedItem(row)}
            emptyMessage="Nenhum registro de auditoria encontrado."
          />
        </div>
      </RegistryPageLayout>

      {/* Drawer Substituição - Dialog for selected audit item */}
      {selectedItem && (
        <Dialog open={Boolean(selectedItem)} onOpenChange={(open) => !open && setSelectedItem(null)}>
          <DialogContent className="max-w-[600px] rounded-2xl p-0 overflow-hidden">
            <div className="relative border-b bg-card px-6 py-5">
              <DialogTitle className="text-xl font-bold">Movimentação {selectedItem.documentNumber}</DialogTitle>
              <DialogDescription className="mt-1.5 text-sm text-muted-foreground">
                Executada por <span className="font-semibold text-foreground">{selectedItem.userName}</span> em {format(new Date(selectedItem.date), "dd/MM/yyyy 'às' HH:mm")}
              </DialogDescription>
            </div>
            
            <div className="px-6 py-5 space-y-4 max-h-[60vh] overflow-auto">
              <div className="grid grid-cols-2 gap-4">
                <div className="p-4 bg-muted/20 rounded-xl border border-border/50">
                  <div className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1">Produto</div>
                  <div className="font-bold text-sm text-foreground">{selectedItem.productName}</div>
                  {selectedItem.variantName && <div className="text-xs text-muted-foreground mt-1">{selectedItem.variantName}</div>}
                </div>
                <div className="p-4 bg-muted/20 rounded-xl border border-border/50">
                  <div className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1">Depósito</div>
                  <div className="font-bold text-sm text-foreground">{selectedItem.branchName}</div>
                </div>
              </div>

              <div className="p-5 bg-muted/10 dark:bg-muted/5 rounded-xl border border-border/50">
                <div className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-4 text-center">Impacto no Saldo Físico</div>
                <div className="flex items-center justify-between font-mono">
                  <div className="text-center flex-1">
                    <div className="text-[10px] text-muted-foreground uppercase mb-1">Antes</div>
                    <div className="text-xl">{selectedItem.physicalBefore}</div>
                  </div>
                  <div className="flex-1 flex justify-center items-center gap-2">
                    <ArrowRightLeft className="w-4 h-4 text-muted-foreground/30" />
                    <div className={cn(
                      "px-4 py-1.5 rounded-full font-bold text-xl border",
                      selectedItem.physicalDelta > 0 ? "bg-emerald-500/10 border-emerald-500/20 text-emerald-600 dark:text-emerald-400" : 
                      selectedItem.physicalDelta < 0 ? "bg-rose-500/10 border-rose-500/20 text-rose-600 dark:text-rose-400" : "bg-muted border-border text-muted-foreground"
                    )}>
                      {selectedItem.physicalDelta > 0 ? "+" : ""}{selectedItem.physicalDelta}
                    </div>
                    <ArrowRightLeft className="w-4 h-4 text-muted-foreground/30" />
                  </div>
                  <div className="text-center flex-1">
                    <div className="text-[10px] text-muted-foreground uppercase mb-1">Depois</div>
                    <div className="text-xl font-bold">{selectedItem.physicalAfter}</div>
                  </div>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div className="p-4 bg-muted/20 rounded-xl border border-border/50">
                  <div className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1">Tipo de Operação</div>
                  <div className="font-mono text-xs font-semibold">{selectedItem.operationType}</div>
                </div>
                <div className="p-4 bg-muted/20 rounded-xl border border-border/50">
                  <div className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1">Documento Base</div>
                  <div className="font-bold text-sm">{selectedItem.documentNumber}</div>
                </div>
              </div>
            </div>

            <div className="border-t bg-muted/30 px-6 py-4 flex items-center justify-end">
              <Button variant="ghost" onClick={() => setSelectedItem(null)}>Fechar</Button>
            </div>
          </DialogContent>
        </Dialog>
      )}
    </>
  );
}
