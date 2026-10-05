"use client";

import React, { useState, useMemo } from "react";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RouteGuard } from "@/components/security/RouteGuard";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import {
  Key,
  Search,
  Shield,
  Layers,
  ArrowRight,
  Sparkles,
  Lock,
  Eye,
  Info,
  Sliders,
  CheckCircle2,
  FileText
} from "lucide-react";
import { CANONICAL_PERMISSIONS, getModuleLabel } from "@/features/admin/rbac/canonicalPermissions";
import Link from "next/link";

const MODULE_FILTERS = [
  { id: "ALL", label: "Todos" },
  { id: "Dashboard", label: "Dashboard" },
  { id: "Customers", label: "Clientes" },
  { id: "Sales", label: "Vendas" },
  { id: "Cash", label: "Caixa" },
  { id: "OS", label: "Ordens de Serviço" },
  { id: "Quotes", label: "Orçamentos" },
  { id: "Stock", label: "Estoque" },
  { id: "Purchases", label: "Compras" },
  { id: "Finance", label: "Financeiro" },
  { id: "Fiscal", label: "Fiscal" },
  { id: "Reports", label: "Relatórios" },
  { id: "Products", label: "Produtos" },
  { id: "Pricing", label: "Precificação" },
  { id: "Admin", label: "Administração" },
  { id: "MedicalNetwork", label: "Médicos & Labs" }
];

export default function AdminPermissionsCatalogPage() {
  const [searchQuery, setSearchQuery] = useState("");
  const [selectedModule, setSelectedModule] = useState("ALL");
  const [selectedRisk, setSelectedRisk] = useState<string>("ALL");

  const filteredPermissions = useMemo(() => {
    return CANONICAL_PERMISSIONS.filter((p) => {
      if (selectedModule !== "ALL" && p.module !== selectedModule) {
        return false;
      }
      if (selectedRisk !== "ALL" && p.riskLevel !== selectedRisk) {
        return false;
      }
      if (searchQuery.trim()) {
        const q = searchQuery.toLowerCase();
        const matchName = p.displayName.toLowerCase().includes(q);
        const matchCode = p.code.toLowerCase().includes(q);
        const matchDesc = p.description.toLowerCase().includes(q);
        const matchMod = p.module.toLowerCase().includes(q);
        return matchName || matchCode || matchDesc || matchMod;
      }
      return true;
    });
  }, [searchQuery, selectedModule, selectedRisk]);

  const stats = useMemo(() => {
    const total = CANONICAL_PERMISSIONS.length;
    const critical = CANONICAL_PERMISSIONS.filter((p) => p.riskLevel === "CRITICAL").length;
    const high = CANONICAL_PERMISSIONS.filter((p) => p.riskLevel === "HIGH").length;
    const medium = CANONICAL_PERMISSIONS.filter((p) => p.riskLevel === "MEDIUM").length;
    const low = CANONICAL_PERMISSIONS.filter((p) => p.riskLevel === "LOW").length;
    return { total, critical, high, medium, low };
  }, []);

  return (
    <RouteGuard permission="admin.permissions.view">
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Administração · Catálogo Canônico de Permissões"
            subtitle="Dicionário de capacidades, níveis de risco, escopos e dependências de segurança do ERP."
            breadcrumbs={[
              { label: "Dashboard", href: "/dashboard" },
              { label: "Administração" },
              { label: "Catálogo de Permissões" }
            ]}
          />
        }
      >
        <div className="space-y-6">
          {/* Banner de Orientação Arquitetural */}
          <div className="flex flex-col md:flex-row items-start md:items-center justify-between gap-4 rounded-2xl border border-border/60 bg-gradient-to-r from-card via-muted/20 to-card p-5 shadow-xs">
            <div className="flex items-start gap-3.5">
              <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-primary/10 text-primary shrink-0 mt-0.5">
                <Key className="h-5 w-5" />
              </div>
              <div>
                <div className="flex items-center gap-2">
                  <h3 className="text-base font-bold text-foreground">Catálogo de Capacidades do Sistema</h3>
                  <Badge variant="outline" className="text-xs font-semibold">
                    100% Somente Leitura
                  </Badge>
                </div>
                <p className="text-xs text-muted-foreground mt-1 max-w-2xl">
                  Este catálogo define formalmente as <strong>153 rotinas protegidas</strong> pelo motor de autorização do ERP.
                  Para conceder ou alterar permissões, utilize a gestão de grupos ou os acessos individuais por colaborador.
                </p>
              </div>
            </div>

            <div className="flex items-center gap-2.5 shrink-0 flex-wrap">
              <Link href="/administracao/perfis">
                <Button variant="outline" className="rounded-full text-xs h-9 gap-1.5 border-border/70">
                  <Shield className="h-3.5 w-3.5 text-primary" />
                  Grupos de Acesso
                </Button>
              </Link>
              <Link href="/administracao/usuarios-perfis">
                <Button className="rounded-full text-xs h-9 gap-1.5 shadow-sm">
                  <Eye className="h-3.5 w-3.5" />
                  Usuários & Acessos
                </Button>
              </Link>
            </div>
          </div>

          {/* Cards Rápidos de Classificação de Risco */}
          <div className="grid grid-cols-2 sm:grid-cols-5 gap-3">
            <div className="rounded-xl border border-border/60 bg-card p-3.5 flex flex-col justify-between">
              <span className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">Total Canônico</span>
              <span className="text-2xl font-black text-foreground mt-1">{stats.total}</span>
            </div>
            <div className="rounded-xl border border-destructive/30 bg-destructive/5 p-3.5 flex flex-col justify-between">
              <span className="text-[11px] font-semibold uppercase tracking-wider text-destructive">Críticas (TENANT)</span>
              <span className="text-2xl font-black text-destructive mt-1">{stats.critical}</span>
            </div>
            <div className="rounded-xl border border-amber-500/30 bg-amber-500/5 p-3.5 flex flex-col justify-between">
              <span className="text-[11px] font-semibold uppercase tracking-wider text-amber-600 dark:text-amber-400">Alto Risco</span>
              <span className="text-2xl font-black text-amber-600 dark:text-amber-400 mt-1">{stats.high}</span>
            </div>
            <div className="rounded-xl border border-blue-500/30 bg-blue-500/5 p-3.5 flex flex-col justify-between">
              <span className="text-[11px] font-semibold uppercase tracking-wider text-blue-600 dark:text-blue-400">Médio Risco</span>
              <span className="text-2xl font-black text-blue-600 dark:text-blue-400 mt-1">{stats.medium}</span>
            </div>
            <div className="rounded-xl border border-emerald-500/30 bg-emerald-500/5 p-3.5 flex flex-col justify-between">
              <span className="text-[11px] font-semibold uppercase tracking-wider text-emerald-600 dark:text-emerald-400">Operacionais (LOW)</span>
              <span className="text-2xl font-black text-emerald-600 dark:text-emerald-400 mt-1">{stats.low}</span>
            </div>
          </div>

          {/* Barra de Filtros e Busca */}
          <div className="rounded-2xl border border-border/60 bg-card p-4 space-y-3 shadow-xs">
            <div className="flex flex-col md:flex-row items-stretch md:items-center justify-between gap-3">
              <div className="relative flex-1">
                <Search className="absolute left-3.5 top-3 h-4 w-4 text-muted-foreground" />
                <Input
                  placeholder="Buscar por código (ex: sales.cancel), nome ou descrição..."
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  className="pl-10 h-10 rounded-xl text-xs bg-background border-border/60"
                />
              </div>

              <div className="flex items-center gap-2 shrink-0">
                <span className="text-xs text-muted-foreground font-medium">Nível de Risco:</span>
                <select
                  value={selectedRisk}
                  onChange={(e) => setSelectedRisk(e.target.value)}
                  className="h-10 rounded-xl border border-border/60 bg-background px-3 text-xs font-medium text-foreground outline-none cursor-pointer"
                >
                  <option value="ALL">Todos os Riscos</option>
                  <option value="CRITICAL">Crítico</option>
                  <option value="HIGH">Alto</option>
                  <option value="MEDIUM">Médio</option>
                  <option value="LOW">Baixo</option>
                </select>
              </div>
            </div>

            {/* Pílulas de Módulos */}
            <div className="flex flex-wrap gap-1.5 pt-2 border-t border-border/40">
              {MODULE_FILTERS.map((m) => {
                const active = selectedModule === m.id;
                return (
                  <Button
                    key={m.id}
                    variant={active ? "default" : "outline"}
                    size="sm"
                    className={`h-7 rounded-full text-xs font-medium ${
                      active ? "shadow-xs" : "border-border/60 text-muted-foreground hover:text-foreground"
                    }`}
                    onClick={() => setSelectedModule(m.id)}
                  >
                    {m.label}
                  </Button>
                );
              })}
            </div>
          </div>

          {/* Tabela do Catálogo Canônico */}
          <div className="rounded-2xl border border-border/60 bg-card overflow-hidden shadow-xs">
            <div className="border-b border-border/60 px-5 py-3.5 bg-muted/20 flex items-center justify-between text-xs text-muted-foreground">
              <span>
                Exibindo <strong className="text-foreground">{filteredPermissions.length}</strong> de {stats.total} capacidades
              </span>
              <span className="font-mono text-[11px]">Architecture Freeze · V3.2 Canonical</span>
            </div>

            {filteredPermissions.length === 0 ? (
              <div className="p-12 text-center text-sm text-muted-foreground">
                Nenhuma capacidade encontrada com os filtros informados.
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="bg-muted/30 text-[11px] font-semibold uppercase tracking-wider text-muted-foreground border-b border-border/60">
                    <tr>
                      <th className="px-5 py-3">Capacidade / Código Canônico</th>
                      <th className="px-4 py-3">Módulo</th>
                      <th className="px-4 py-3">Risco</th>
                      <th className="px-4 py-3">Escopo</th>
                      <th className="px-4 py-3">Dependências</th>
                      <th className="px-4 py-3">Alçada Associada</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border/40">
                    {filteredPermissions.map((p) => {
                      const isCritical = p.riskLevel === "CRITICAL";
                      const isHigh = p.riskLevel === "HIGH";
                      const isMedium = p.riskLevel === "MEDIUM";

                      return (
                        <tr key={p.code} className="hover:bg-muted/20 transition-colors">
                          <td className="px-5 py-3.5">
                            <div className="font-semibold text-foreground text-xs">{p.displayName}</div>
                            <div className="font-mono text-[11px] text-muted-foreground mt-0.5">{p.code}</div>
                            <p className="text-[11px] text-muted-foreground/90 mt-1 line-clamp-1">{p.description}</p>
                          </td>
                          <td className="px-4 py-3.5 whitespace-nowrap">
                            <Badge variant="outline" className="text-[11px] font-normal border-border/60">
                              {getModuleLabel(p.module)}
                            </Badge>
                          </td>
                          <td className="px-4 py-3.5 whitespace-nowrap">
                            {isCritical ? (
                              <Badge variant="destructive" className="text-[10px] font-bold px-2 py-0.5">
                                CRÍTICO
                              </Badge>
                            ) : isHigh ? (
                              <Badge className="bg-amber-500/10 text-amber-600 dark:text-amber-400 text-[10px] font-bold px-2 py-0.5 border-amber-500/30">
                                ALTO
                              </Badge>
                            ) : isMedium ? (
                              <Badge className="bg-blue-500/10 text-blue-600 dark:text-blue-400 text-[10px] font-medium px-2 py-0.5 border-blue-500/30">
                                MÉDIO
                              </Badge>
                            ) : (
                              <Badge variant="secondary" className="text-[10px] font-normal px-2 py-0.5">
                                BAIXO
                              </Badge>
                            )}
                          </td>
                          <td className="px-4 py-3.5 whitespace-nowrap text-xs text-muted-foreground">
                            {p.supportsScope ? (
                              <span className="inline-flex items-center gap-1 font-medium text-foreground">
                                <Layers className="h-3 w-3 text-muted-foreground" /> Filial / Loja
                              </span>
                            ) : (
                              <span className="inline-flex items-center gap-1 font-medium text-muted-foreground">
                                <Lock className="h-3 w-3" /> Global (Tenant)
                              </span>
                            )}
                          </td>
                          <td className="px-4 py-3.5 whitespace-nowrap">
                            {p.dependencies ? (
                              <div className="inline-flex items-center gap-1">
                                <Badge variant="secondary" className="font-mono text-[10px] px-1.5 py-0 bg-muted/60">
                                  {p.dependencies}
                                </Badge>
                              </div>
                            ) : (
                              <span className="text-xs text-muted-foreground/60">—</span>
                            )}
                          </td>
                          <td className="px-4 py-3.5 whitespace-nowrap">
                            {p.policyKey ? (
                              <div className="inline-flex items-center gap-1">
                                <Sliders className="h-3 w-3 text-primary" />
                                <span className="font-mono text-[11px] text-primary">{p.policyKey}</span>
                              </div>
                            ) : (
                              <span className="text-xs text-muted-foreground/60">—</span>
                            )}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      </RegistryPageLayout>
    </RouteGuard>
  );
}
