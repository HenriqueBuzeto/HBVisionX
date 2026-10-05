"use client";

import React, { useState } from "react";
import { toast } from "sonner";

// Core UI & Layout Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";

// Primitives
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Plus, ChevronRight, ChevronDown, RefreshCcw } from "lucide-react";
import { cn } from "@/lib/utils";
import { FinancialFilterState } from "@/components/financial/types";

type AccountNode = {
  id: string;
  code: string;
  name: string;
  type: "inflow" | "outflow" | "total";
  children?: AccountNode[];
};

export default function PlanoContasPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [openCreate, setOpenCreate] = useState(false);

  // Form States
  const [newCode, setNewCode] = useState("");
  const [newName, setNewName] = useState("");
  const [newType, setNewType] = useState<"inflow" | "outflow">("inflow");

  const [expandedNodes, setExpandedNodes] = useState<Record<string, boolean>>({
    "1": true,
    "2": true
  });

  const toggleNode = (id: string) => {
    setExpandedNodes((prev) => ({ ...prev, [id]: !prev[id] }));
  };

  const [accounts, setAccounts] = useState<AccountNode[]>([
    {
      id: "1",
      code: "1.000",
      name: "Receitas Operacionais",
      type: "inflow",
      children: [
        { id: "1.1", code: "1.100", name: "Receitas de Vendas", type: "inflow" },
        { id: "1.2", code: "1.200", name: "Receitas de Serviços", type: "inflow" }
      ]
    },
    {
      id: "2",
      code: "2.000",
      name: "Despesas Operacionais",
      type: "outflow",
      children: [
        { id: "2.1", code: "2.100", name: "Custo com Pessoal", type: "outflow" },
        { id: "2.2", code: "2.200", name: "Infraestrutura e Aluguel", type: "outflow" }
      ]
    }
  ]);

  const handleCreate = () => {
    if (!newCode || !newName) {
      toast.error("Por favor, preencha todos os campos.");
      return;
    }

    const parentCode = newCode.split(".")[0];
    const newChild: AccountNode = {
      id: Math.random().toString(),
      code: newCode,
      name: newName,
      type: newType
    };

    setAccounts((prev) =>
      prev.map((acc) => {
        if (acc.code.startsWith(parentCode)) {
          return {
            ...acc,
            children: [...(acc.children || []), newChild]
          };
        }
        return acc;
      })
    );

    toast.success("Conta adicionada com sucesso!");
    setOpenCreate(false);
    setNewCode("");
    setNewName("");
  };

  const renderNodeRows = (node: AccountNode, depth = 0) => {
    const isExpanded = !!expandedNodes[node.id];
    const hasChildren = node.children && node.children.length > 0;

    return (
      <React.Fragment key={node.id}>
        <TableRow
          onClick={() => hasChildren && toggleNode(node.id)}
          className={cn(
            "border-b border-border/20 dark:border-white/[0.02] hover:bg-muted/10 dark:hover:bg-white/[0.01]",
            hasChildren ? "cursor-pointer" : ""
          )}
        >
          <TableCell className="text-xs font-semibold py-3 flex items-center gap-1.5" style={{ paddingLeft: `${depth * 16 + 12}px` }}>
            {hasChildren ? (
              isExpanded ? <ChevronDown className="h-4 w-4 text-muted-foreground" /> : <ChevronRight className="h-4 w-4 text-muted-foreground" />
            ) : (
              <span className="w-4" />
            )}
            <span className="font-mono text-muted-foreground/60 mr-2">{node.code}</span>
            <span>{node.name}</span>
          </TableCell>
          <TableCell className="text-xs py-3 text-right pr-6">
            <span className={cn(
              "px-2 py-0.5 rounded-full text-[9px] font-bold uppercase",
              node.type === "inflow" ? "bg-emerald-500/10 text-emerald-500" : "bg-rose-500/10 text-rose-500"
            )}>
              {node.type === "inflow" ? "Entrada" : "Saída"}
            </span>
          </TableCell>
        </TableRow>
        {hasChildren && isExpanded && node.children!.map((child) => renderNodeRows(child, depth + 1))}
      </React.Fragment>
    );
  };

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Plano de Contas"
        description="Organização e estruturação categórica de receitas e despesas operacionais da empresa."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro" },
          { label: "Plano de Contas" }
        ]}
        pageKey="plano-contas"
        actions={
          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={() => setLoading(true)}
              className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center"
            >
              <RefreshCcw className="h-4 w-4" />
            </Button>
            <Button
              onClick={() => setOpenCreate(true)}
              size="sm"
              className="h-9 rounded-full px-4 font-semibold gap-1.5"
            >
              <Plus className="h-4 w-4" />
              Adicionar Conta
            </Button>
          </div>
        }
      />

      <FinancialFilters onChange={setFilterState} />

      <div className="rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card overflow-hidden shadow-sm">
        <Table>
          <TableHeader className="bg-muted/40 dark:bg-white/[0.01]">
            <TableRow>
              <TableHead className="text-xs font-bold text-muted-foreground uppercase tracking-wider py-3 pl-6">Descrição / Conta</TableHead>
              <TableHead className="text-xs font-bold text-muted-foreground uppercase tracking-wider py-3 text-right pr-6">Tipo</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {accounts.map((node) => renderNodeRows(node))}
          </TableBody>
        </Table>
      </div>

      {/* Dialog: Create Account */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Nova Conta Contábil</DialogTitle>
              <DialogDescription className="text-xs">Registre uma nova classificação contábil estruturada.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label className="text-muted-foreground block mb-1">Código Estruturado</label>
                <Input className="h-9 rounded-xl text-xs" value={newCode} onChange={(e) => setNewCode(e.target.value)} placeholder="Ex.: 1.300" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Nome da Conta</label>
                <Input className="h-9 rounded-xl text-xs" value={newName} onChange={(e) => setNewName(e.target.value)} placeholder="Ex.: Venda E-commerce" />
              </div>
              <div className="sm:col-span-2">
                <label className="text-muted-foreground block mb-1">Natureza</label>
                <Select value={newType} onValueChange={(v) => setNewType(v as any)}>
                  <SelectTrigger className="h-9 rounded-xl text-xs">
                    <SelectValue placeholder="Selecione..." />
                  </SelectTrigger>
                  <SelectContent className="rounded-xl border border-border bg-popover text-xs">
                    <SelectItem value="inflow" className="rounded-lg cursor-pointer">Entrada / Receita</SelectItem>
                    <SelectItem value="outflow" className="rounded-lg cursor-pointer">Saída / Despesa</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">
                Confirmar
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
