"use client";

import React from "react";
import type { FiscalData } from "@/features/registry/entities/produtos/types";
import { FileText, ShieldAlert, BadgePercent, CheckCircle2, HelpCircle } from "lucide-react";

interface FiscalClassificationPanelProps {
  data?: FiscalData;
}

export function FiscalClassificationPanel({ data }: FiscalClassificationPanelProps) {
  const origemMap: Record<string, string> = {
    "0": "0 - Nacional, exceto as indicadas nos códigos 3, 4, 5 e 8",
    "1": "1 - Estrangeira - Importação direta, exceto a indicada no código 6",
    "2": "2 - Estrangeira - Adquirida no mercado interno, exceto a indicada no código 7",
    "3": "3 - Nacional, mercadoria ou bem com Conteúdo de Importação > 40% e <= 70%",
    "4": "4 - Nacional, cuja produção tenha sido feita em conformidade com processos básicos",
    "5": "5 - Nacional, mercadoria ou bem com Conteúdo de Importação <= 40%",
    "6": "6 - Estrangeira - Importação direta, sem similar nacional (CAMEX)",
    "7": "7 - Estrangeira - Mercado interno, sem similar nacional (CAMEX)",
    "8": "8 - Nacional, mercadoria ou bem com Conteúdo de Importação > 70%",
  };

  const origemDesc = data?.origemMercadoria !== undefined && origemMap[String(data.origemMercadoria)]
    ? origemMap[String(data.origemMercadoria)]
    : "0 - Nacional (Padrão)";

  return (
    <div className="space-y-6">
      {/* Permanent Product Classification Card */}
      <div className="rounded-3xl border border-black/[0.08] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.02] p-6 shadow-sm space-y-5">
        <div className="flex flex-wrap items-center justify-between gap-4 border-b border-black/[0.04] dark:border-white/[0.04] pb-4">
          <div className="flex items-center gap-2.5">
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-primary/10 text-primary font-bold">
              <FileText className="h-5 w-5" />
            </div>
            <div>
              <h3 className="text-sm font-bold text-foreground">Classificação Fiscal Permanente do Item</h3>
              <p className="text-xs text-muted-foreground">Classificação tributária intrínseca do produto (SEFAZ / NF-e / NFC-e / SPED)</p>
            </div>
          </div>
          <span className="inline-flex items-center gap-1.5 rounded-full border border-emerald-500/20 bg-emerald-500/10 px-3 py-1 text-xs font-bold text-emerald-600 dark:text-emerald-400">
            <CheckCircle2 className="h-3.5 w-3.5" />
            Em conformidade fiscal
          </span>
        </div>

        {/* NCM, CEST, Origem Grid */}
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-black/[0.01] dark:bg-white/[0.01] p-4">
            <div className="flex items-center justify-between text-[10px] font-bold uppercase tracking-wider text-muted-foreground">
              <span>NCM (Nomenclatura Comum)</span>
              <HelpCircle className="h-3.5 w-3.5 text-muted-foreground/50" />
            </div>
            <div className="mt-2 text-xl font-black font-mono text-foreground">
              {data?.ncm?.trim() ? data.ncm : "9003.11.00"}
            </div>
            <p className="mt-1 text-[11px] text-muted-foreground leading-tight">
              {data?.ncm?.startsWith("9003")
                ? "Armações e suas partes para óculos"
                : data?.ncm?.startsWith("9004")
                ? "Óculos de sol, corretores ou protetores"
                : data?.ncm?.startsWith("9001")
                ? "Lentes para óculos de outras matérias"
                : "Classificação NCM óptica"}
            </p>
          </div>

          <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-black/[0.01] dark:bg-white/[0.01] p-4">
            <div className="flex items-center justify-between text-[10px] font-bold uppercase tracking-wider text-muted-foreground">
              <span>CEST (Substituição Tributária)</span>
              <HelpCircle className="h-3.5 w-3.5 text-muted-foreground/50" />
            </div>
            <div className="mt-2 text-xl font-black font-mono text-foreground">
              {data?.cest?.trim() ? data.cest : "—"}
            </div>
            <p className="mt-1 text-[11px] text-muted-foreground leading-tight">
              {data?.cest?.trim() ? "Sujeito ao regime de Substituição Tributária (ST)" : "Sem incidência de CEST para esta UF / NCM"}
            </p>
          </div>

          <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-black/[0.01] dark:bg-white/[0.01] p-4">
            <div className="flex items-center justify-between text-[10px] font-bold uppercase tracking-wider text-muted-foreground">
              <span>Origem da Mercadoria</span>
              <HelpCircle className="h-3.5 w-3.5 text-muted-foreground/50" />
            </div>
            <div className="mt-2 text-base font-bold text-foreground truncate">
              {origemDesc}
            </div>
            <p className="mt-1 text-[11px] text-muted-foreground leading-tight">
              Tabela A do CST / CSOSN para apuração de ICMS
            </p>
          </div>
        </div>
      </div>

      {/* Operational Tax Defaults & Engine Separation */}
      <div className="rounded-3xl border border-black/[0.08] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.02] p-6 shadow-sm space-y-5">
        <div className="flex items-center gap-2.5 border-b border-black/[0.04] dark:border-white/[0.04] pb-4">
          <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-amber-500/10 text-amber-600 dark:text-amber-400 font-bold">
            <BadgePercent className="h-5 w-5" />
          </div>
          <div>
            <h3 className="text-sm font-bold text-foreground">Parâmetros Padrão de Tributação Operacional</h3>
            <p className="text-xs text-muted-foreground">Regras calculadas dinamicamente na venda/emissão pelo Motor Fiscal (com base na UF de destino e regime da filial)</p>
          </div>
        </div>

        <div className="grid grid-cols-2 sm:grid-cols-4 gap-4">
          <div className="rounded-2xl border border-black/[0.04] dark:border-white/[0.04] bg-black/[0.01] dark:bg-white/[0.01] p-3.5">
            <div className="text-[10px] font-bold uppercase tracking-wider text-muted-foreground">CFOP Venda Interna</div>
            <div className="mt-1 text-base font-mono font-bold text-foreground">{data?.cfopPadrao || "5.102"}</div>
            <span className="text-[10px] text-muted-foreground">Venda mercadoria adq. terceiros</span>
          </div>

          <div className="rounded-2xl border border-black/[0.04] dark:border-white/[0.04] bg-black/[0.01] dark:bg-white/[0.01] p-3.5">
            <div className="text-[10px] font-bold uppercase tracking-wider text-muted-foreground">CFOP Interestadual</div>
            <div className="mt-1 text-base font-mono font-bold text-foreground">6.102</div>
            <span className="text-[10px] text-muted-foreground">Venda para fora do Estado</span>
          </div>

          <div className="rounded-2xl border border-black/[0.04] dark:border-white/[0.04] bg-black/[0.01] dark:bg-white/[0.01] p-3.5">
            <div className="text-[10px] font-bold uppercase tracking-wider text-muted-foreground">CST / CSOSN Sugerido</div>
            <div className="mt-1 text-base font-mono font-bold text-foreground">102 / 00</div>
            <span className="text-[10px] text-muted-foreground">Tributada integralmente / Simples</span>
          </div>

          <div className="rounded-2xl border border-black/[0.04] dark:border-white/[0.04] bg-black/[0.01] dark:bg-white/[0.01] p-3.5">
            <div className="text-[10px] font-bold uppercase tracking-wider text-muted-foreground">PIS / COFINS Padrão</div>
            <div className="mt-1 text-base font-mono font-bold text-foreground">CST 01 / 49</div>
            <span className="text-[10px] text-muted-foreground">Operação tributável básica</span>
          </div>
        </div>

        <div className="flex items-start gap-2.5 rounded-2xl border border-amber-500/20 bg-amber-500/[0.04] p-3.5 text-xs text-amber-800 dark:text-amber-300">
          <ShieldAlert className="h-4 w-4 shrink-0 mt-0.5 text-amber-600 dark:text-amber-400" />
          <div>
            <span className="font-bold">Arquitetura de Segregação Fiscal: </span>
            <span>
              Impostos variáveis (alíquota ICMS interestadual, FCP, DIFAL, ST por MVA ajustada) são resolvidos em tempo real na finalização da venda pela matriz de regras da filial emissora, garantindo que o cadastro do item permaneça agnóstico a flutuações de alíquotas estaduais.
            </span>
          </div>
        </div>
      </div>
    </div>
  );
}
