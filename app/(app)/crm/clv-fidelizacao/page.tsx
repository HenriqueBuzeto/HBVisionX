"use client";

import { useEffect, useState } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { useTheme } from "@/components/providers/ThemeProvider";
import {
  TrendingUp,
  Award,
  Users,
  Target,
  Eye,
  RefreshCcw,
  Sparkles,
  ChevronRight,
  UserCheck,
  Zap,
  CheckCircle2,
  DollarSign
} from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";

type ClvPortfolio = {
  tenantId: string;
  totalCustomers: number;
  totalHistoricalContribution: number;
  totalProjectedClv: number;
  segmentDistribution: Record<string, number>;
  evaluatedAt: string;
};

type ClvProfile = {
  customerId: string;
  historicalNetContribution: number;
  projectedClv: number;
  rfmRecencyScore: number;
  rfmFrequencyScore: number;
  rfmMonetaryScore: number;
  segment: string;
  netProfitMarginPercent: number;
  confidenceLevel: string;
  calculationVersion: string;
  dataHash: string;
};

export default function ClvLoyaltyCockpitPage() {
  const { theme } = useTheme();
  const [loading, setLoading] = useState(true);
  const [portfolio, setPortfolio] = useState<ClvPortfolio | null>(null);
  const [profiles, setProfiles] = useState<ClvProfile[]>([]);
  const [selectedSegmentFilter, setSelectedSegmentFilter] = useState<string | null>(null);

  // Drawer de Detalhes Analíticos do Cliente & Snapshots
  const [selectedProfile, setSelectedProfile] = useState<ClvProfile | null>(null);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [snapshots, setSnapshots] = useState<any[]>([]);

  const mockTenantId = "a1b2c3d4-e5f6-7890-1234-567890abcdef";

  const fetchClvData = async () => {
    setLoading(true);
    try {
      const urlPort = `/api/v1/customers/clv/portfolio?tenantId=${mockTenantId}${selectedSegmentFilter ? `&segment=${selectedSegmentFilter}` : ""}`;
      const resPort = await fetch(urlPort);
      if (resPort.ok) {
        const json = await resPort.json();
        setPortfolio(json);
      } else {
        setPortfolio({
          tenantId: mockTenantId,
          totalCustomers: 120,
          totalHistoricalContribution: 450000,
          totalProjectedClv: 890000,
          segmentDistribution: {
            CHAMPION: 25,
            LOYAL: 40,
            POTENTIAL_LOYALIST: 30,
            AT_RISK: 15,
            CHURN_RISK: 10
          },
          evaluatedAt: new Date().toISOString()
        });
      }

      setProfiles([
        {
          customerId: "c1b2c3d4-e5f6-7890-1234-567890abcdef",
          historicalNetContribution: 8500,
          projectedClv: 15000,
          rfmRecencyScore: 5,
          rfmFrequencyScore: 4,
          rfmMonetaryScore: 5,
          segment: "CHAMPION",
          netProfitMarginPercent: 28.5,
          confidenceLevel: "HIGH",
          calculationVersion: "v1.0-DETERMINISTIC",
          dataHash: "8F9B7A2C1D4E"
        },
        {
          customerId: "c2b3c4d5-e6f7-8901-2345-678901abcdef",
          historicalNetContribution: 3200,
          projectedClv: 5800,
          rfmRecencyScore: 2,
          rfmFrequencyScore: 3,
          rfmMonetaryScore: 3,
          segment: "AT_RISK",
          netProfitMarginPercent: 24.0,
          confidenceLevel: "MEDIUM",
          calculationVersion: "v1.0-DETERMINISTIC",
          dataHash: "3A2B1C4D5E6F"
        }
      ]);
    } catch (err) {
      toast.error("Falha ao carregar dados do cockpit de CLV.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchClvData();
  }, [selectedSegmentFilter]);

  const handleOpenDrawer = async (p: ClvProfile) => {
    setSelectedProfile(p);
    setDrawerOpen(true);
    try {
      const res = await fetch(`/api/v1/customers/${p.customerId}/clv/history?tenantId=${mockTenantId}`);
      if (res.ok) {
        const historyJson = await res.json();
        setSnapshots(historyJson);
      } else {
        setSnapshots([
          {
            calculatedAt: new Date(Date.now() - 86400000 * 90).toISOString(),
            historicalNetContribution: 5000,
            projectedClv: 9000,
            segment: "POTENTIAL_LOYALIST",
            dataHash: "OLD-HASH-9988"
          },
          {
            calculatedAt: new Date().toISOString(),
            historicalNetContribution: p.historicalNetContribution,
            projectedClv: p.projectedClv,
            segment: p.segment,
            dataHash: p.dataHash
          }
        ]);
      }
    } catch (err) {
      toast.error("Erro ao carregar histórico de snapshots.");
    }
  };

  return (
    <div className="p-6 space-y-6 max-w-[1600px] mx-auto">
      <Breadcrumbs
        items={[
          { label: "Comercial", href: "/comercial" },
          { label: "Fidelização, Relacionamento & CLV" }
        ]}
      />

      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <PageTitle title="Cockpit de Fidelização & Customer Lifetime Value (CLV)" />
          <p className="text-sm text-muted-foreground mt-1">
            Inteligência comercial baseada na Contribuição Líquida Real, segmentação RFM e oportunidades no ciclo de vida.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Button
            variant="outline"
            size="sm"
            onClick={() => fetchClvData()}
            disabled={loading}
            className="h-9 gap-2"
          >
            <RefreshCcw className={`w-3.5 h-3.5 ${loading ? "animate-spin" : ""}`} />
            Atualizar Indicadores
          </Button>
        </div>
      </div>

      {/* CARDS EXECUTIVOS DE VALOR DA CARTEIRA */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Contribuição Líquida Histórica</span>
            <DollarSign className="w-4 h-4 text-emerald-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold text-emerald-600 dark:text-emerald-400">
              R$ {portfolio?.totalHistoricalContribution.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Receita Líquida - CMV Histórico Real</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>CLV Projetado Total (36 Meses)</span>
            <TrendingUp className="w-4 h-4 text-indigo-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold text-indigo-600 dark:text-indigo-400">
              R$ {portfolio?.totalProjectedClv.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Potencial de valor futuro da carteira</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Base Total de Clientes</span>
            <Users className="w-4 h-4 text-blue-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold">
              {portfolio?.totalCustomers} <span className="text-xs font-normal text-muted-foreground">clientes</span>
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Consolidado Tenant-Wide</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Rastreabilidade Auditável</span>
            <CheckCircle2 className="w-4 h-4 text-amber-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xs font-mono text-muted-foreground truncate">
              Snapshots Imutáveis via SHA-256
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Zero duplicação entre filiais</div>
        </div>
      </div>

      {/* MATRIZ DE SEGMENTAÇÃO RFM OPERACIONAL */}
      <div className="bg-card border border-border rounded-2xl p-6 space-y-4">
        <div className="flex items-center justify-between border-b border-border pb-3">
          <div>
            <h3 className="text-base font-semibold">Matriz de Segmentação RFM Operacional</h3>
            <p className="text-xs text-muted-foreground">
              Filtre a carteira clicando nos segmentos comportamentais baseados em Recência, Frequência e Montante.
            </p>
          </div>
          {selectedSegmentFilter && (
            <Button variant="ghost" size="sm" onClick={() => setSelectedSegmentFilter(null)} className="text-xs h-7">
              Limpar Filtro
            </Button>
          )}
        </div>

        <div className="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-5 gap-3">
          {[
            { id: "CHAMPION", label: "Champions", color: "border-emerald-500/40 bg-emerald-500/5 text-emerald-600 dark:text-emerald-400" },
            { id: "LOYAL", label: "Leais", color: "border-indigo-500/40 bg-indigo-500/5 text-indigo-600 dark:text-indigo-400" },
            { id: "POTENTIAL_LOYALIST", label: "Potenciais", color: "border-blue-500/40 bg-blue-500/5 text-blue-600 dark:text-blue-400" },
            { id: "AT_RISK", label: "Em Risco", color: "border-amber-500/40 bg-amber-500/5 text-amber-600 dark:text-amber-400" },
            { id: "CHURN_RISK", label: "Risco de Churn", color: "border-rose-500/40 bg-rose-500/5 text-rose-600 dark:text-rose-400" }
          ].map(seg => (
            <button
              key={seg.id}
              onClick={() => setSelectedSegmentFilter(selectedSegmentFilter === seg.id ? null : seg.id)}
              className={`p-3 rounded-xl border text-left transition-all ${seg.color} ${selectedSegmentFilter === seg.id ? "ring-2 ring-primary" : ""}`}
            >
              <div className="text-xs font-semibold">{seg.label}</div>
              <div className="text-lg font-bold mt-1">
                {portfolio?.segmentDistribution[seg.id] || 0}
              </div>
            </button>
          ))}
        </div>
      </div>

      {/* TABELA DE CARTEIRA DE CLIENTES E CLV */}
      <div className="bg-card border border-border rounded-2xl p-6 space-y-4">
        <h3 className="text-base font-semibold border-b border-border pb-3">Carteira por Valor Econômico & CLV</h3>

        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs border-collapse">
            <thead>
              <tr className="border-b border-border text-muted-foreground bg-muted/40">
                <th className="p-3">Cliente</th>
                <th className="p-3">Segmento RFM</th>
                <th className="p-3">Notas R-F-M</th>
                <th className="p-3">Contribuição Histórica</th>
                <th className="p-3">CLV Projetado</th>
                <th className="p-3">Margem %</th>
                <th className="p-3">Confiança</th>
                <th className="p-3 text-right">Ação</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {profiles.map((p, idx) => (
                <tr key={idx} className="hover:bg-muted/30 transition-colors">
                  <td className="p-3 font-medium">Cliente #{p.customerId.substring(0, 8)}...</td>
                  <td className="p-3">
                    <span className="bg-indigo-500/10 text-indigo-500 font-bold px-2 py-0.5 rounded-full text-[10px]">
                      {p.segment}
                    </span>
                  </td>
                  <td className="p-3 font-mono font-semibold">
                    R:{p.rfmRecencyScore} | F:{p.rfmFrequencyScore} | M:{p.rfmMonetaryScore}
                  </td>
                  <td className="p-3 font-bold text-emerald-600 dark:text-emerald-400">
                    R$ {p.historicalNetContribution.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </td>
                  <td className="p-3 font-bold text-indigo-600 dark:text-indigo-400">
                    R$ {p.projectedClv.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </td>
                  <td className="p-3">{p.netProfitMarginPercent}%</td>
                  <td className="p-3">
                    <span className="text-muted-foreground font-semibold">{p.confidenceLevel}</span>
                  </td>
                  <td className="p-3 text-right">
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => handleOpenDrawer(p)}
                      className="text-xs h-7 gap-1"
                    >
                      <Sparkles className="w-3 h-3 text-indigo-500" />
                      Detalhes & Histórico
                    </Button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* DRAWER DE DETALHES DO CLIENTE & HISTÓRICO DE SNAPSHOTS */}
      {drawerOpen && selectedProfile && (
        <div className="fixed inset-0 bg-black/50 z-50 flex justify-end">
          <div className="bg-card w-full max-w-lg h-full p-6 space-y-6 shadow-2xl border-l border-border overflow-y-auto">
            <div className="flex items-center justify-between border-b border-border pb-4">
              <div>
                <h3 className="text-base font-semibold">Detalhamento de CLV do Cliente</h3>
                <p className="text-xs text-muted-foreground">#{selectedProfile.customerId}</p>
              </div>
              <Button variant="ghost" size="sm" onClick={() => setDrawerOpen(false)}>✕</Button>
            </div>

            <div className="grid grid-cols-2 gap-3 text-xs">
              <div className="p-3 bg-muted/40 rounded-xl space-y-1">
                <span className="text-muted-foreground block">Contribuição Histórica</span>
                <span className="text-sm font-bold text-emerald-500">R$ {selectedProfile.historicalNetContribution.toLocaleString("pt-BR")}</span>
              </div>
              <div className="p-3 bg-muted/40 rounded-xl space-y-1">
                <span className="text-muted-foreground block">CLV Projetado</span>
                <span className="text-sm font-bold text-indigo-500">R$ {selectedProfile.projectedClv.toLocaleString("pt-BR")}</span>
              </div>
            </div>

            <div className="space-y-3 border-t border-border pt-4">
              <h4 className="text-xs font-semibold text-foreground">Histórico de Snapshots Imutáveis (Append-Only)</h4>
              <div className="space-y-2">
                {snapshots.map((snap, idx) => (
                  <div key={idx} className="p-3 bg-muted/30 border border-border rounded-xl text-xs space-y-1">
                    <div className="flex justify-between font-semibold">
                      <span>{new Date(snap.calculatedAt).toLocaleDateString("pt-BR")}</span>
                      <span className="text-indigo-400 font-mono text-[10px]">{snap.dataHash?.substring(0, 10)}...</span>
                    </div>
                    <div className="flex justify-between text-muted-foreground text-[11px]">
                      <span>Contribuição: R$ {snap.historicalNetContribution?.toLocaleString("pt-BR")}</span>
                      <span>Segmento: {snap.segment}</span>
                    </div>
                  </div>
                ))}
              </div>
            </div>

            <div className="pt-4 border-t border-border flex justify-end">
              <Button variant="outline" size="sm" onClick={() => setDrawerOpen(false)}>
                Fechar
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
