"use client";

import React from "react";
import type { ProdutoOpticoLente } from "@/features/registry/entities/produtos/types";
import { Sparkles, Layers, ShieldCheck, CheckCircle2, XCircle, Award } from "lucide-react";

interface OpticalLensTechnicalPanelProps {
  data?: ProdutoOpticoLente;
}

export function OpticalLensTechnicalPanel({ data }: OpticalLensTechnicalPanelProps) {
  const treatments = [
    { label: "Filtro Luz Azul (Blue Light)", active: data?.luzAzul ?? false, desc: "Proteção contra emissão digital" },
    { label: "Tratamento Antirreflexo (AR)", active: data?.antirreflexo ?? false, desc: "Camada anti-ofuscamento e hidrorrepelente" },
    { label: "Fotossensível / Transitions", active: data?.fotossensivel ?? false, desc: "Escurecimento automático sob raios UV" },
    { label: "Lente Polarizada", active: data?.polarizada ?? false, desc: "Eliminação de reflexos horizontais" },
    { label: "Proteção UV400", active: true, desc: "Bloqueio de 100% de radiação UVA e UVB" },
    { label: "Camada Anti-Risco (Hard Coat)", active: true, desc: "Resistência a abrasão e riscos superficiais" },
  ];

  return (
    <div className="space-y-6">
      {/* Top Banner Optical Engineering */}
      <div className="relative overflow-hidden rounded-3xl border border-black/[0.08] dark:border-white/[0.08] bg-gradient-to-br from-white/90 via-sky-50/50 to-indigo-50/30 dark:from-white/[0.04] dark:via-transparent dark:to-indigo-950/10 p-6 shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-4 border-b border-black/[0.04] dark:border-white/[0.04] pb-4">
          <div className="flex items-center gap-2.5">
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-sky-500/10 text-sky-600 dark:text-sky-400 font-bold">
              <Sparkles className="h-5 w-5" />
            </div>
            <div>
              <h3 className="text-sm font-bold text-foreground">Especificações Dióptricas & Tecnologia Oftálmica</h3>
              <p className="text-xs text-muted-foreground">Classificação de índice de refração, design de bloco e tecnologia óptica</p>
            </div>
          </div>
          <div className="inline-flex items-center gap-1.5 rounded-full border border-sky-500/20 bg-sky-500/10 px-3 py-1 text-xs font-bold text-sky-600 dark:text-sky-400">
            <span>Índice {data?.indice || "1.50"} ▫ {data?.tipoLente ? data.tipoLente.toUpperCase() : "VISÃO SIMPLES"}</span>
          </div>
        </div>

        {/* Index & Core Highlights */}
        <div className="grid grid-cols-2 sm:grid-cols-4 gap-4 mt-5">
          <div className="rounded-2xl border border-sky-500/20 bg-sky-500/[0.04] p-4 text-center">
            <div className="text-[10px] font-bold uppercase tracking-wider text-sky-700 dark:text-sky-400">Índice de Refração</div>
            <div className="mt-1 text-2xl font-black text-foreground">{data?.indice || "1.50"}</div>
            <span className="text-[10px] text-muted-foreground">
              {Number(data?.indice) >= 1.67 ? "Alto Índice (Ultra Fina)" : Number(data?.indice) >= 1.59 ? "Médio Índice (Poli)" : "Índice Padrão (CR-39)"}
            </span>
          </div>

          <div className="rounded-2xl border border-indigo-500/20 bg-indigo-500/[0.04] p-4 text-center">
            <div className="text-[10px] font-bold uppercase tracking-wider text-indigo-700 dark:text-indigo-400">Design da Lente</div>
            <div className="mt-1 text-lg font-black text-foreground capitalize truncate">{data?.tipoLente || "Visão Simples"}</div>
            <span className="text-[10px] text-muted-foreground">Geometria Oftálmica</span>
          </div>

          <div className="rounded-2xl border border-emerald-500/20 bg-emerald-500/[0.04] p-4 text-center">
            <div className="text-[10px] font-bold uppercase tracking-wider text-emerald-700 dark:text-emerald-400">Material do Bloco</div>
            <div className="mt-1 text-lg font-black text-foreground capitalize truncate">{data?.material || "Resina Orgânica"}</div>
            <span className="text-[10px] text-muted-foreground">Composição química</span>
          </div>

          <div className="rounded-2xl border border-amber-500/20 bg-amber-500/[0.04] p-4 text-center">
            <div className="text-[10px] font-bold uppercase tracking-wider text-amber-700 dark:text-amber-400">Garantia / Lab</div>
            <div className="mt-1 text-lg font-black text-foreground">{data?.garantiaMeses ? `${data.garantiaMeses} Meses` : "12 Meses"}</div>
            <span className="text-[10px] text-muted-foreground">Garantia contra defeito</span>
          </div>
        </div>
      </div>

      {/* Treatments & Optical Coatings Grid */}
      <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-5">
        <div className="flex items-center justify-between border-b border-black/[0.04] dark:border-white/[0.04] pb-3 mb-4">
          <div className="flex items-center gap-2 text-[10px] font-bold uppercase tracking-[0.15em] text-muted-foreground/80">
            <ShieldCheck className="h-4 w-4 text-primary" />
            <span>Tratamentos, Filtros e Camadas Aplicadas</span>
          </div>
          <span className="text-xs font-semibold text-muted-foreground">Certificação Laboratorial</span>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3.5">
          {treatments.map((t, idx) => (
            <div
              key={idx}
              className={`rounded-2xl border p-4 transition-all ${
                t.active
                  ? "border-emerald-500/30 bg-emerald-500/[0.03] dark:bg-emerald-500/[0.02]"
                  : "border-black/[0.04] dark:border-white/[0.04] bg-black/[0.01] dark:bg-white/[0.01] opacity-60"
              }`}
            >
              <div className="flex items-start justify-between">
                <div className="space-y-1">
                  <div className="text-xs font-bold text-foreground">{t.label}</div>
                  <div className="text-[11px] text-muted-foreground leading-tight">{t.desc}</div>
                </div>
                {t.active ? (
                  <CheckCircle2 className="h-4 w-4 text-emerald-500 shrink-0 mt-0.5" />
                ) : (
                  <XCircle className="h-4 w-4 text-muted-foreground/40 shrink-0 mt-0.5" />
                )}
              </div>
            </div>
          ))}
        </div>
      </div>

      {/* Lab & Line specifications */}
      <div className="grid gap-4 lg:grid-cols-2">
        <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-5">
          <div className="text-[10px] font-bold uppercase tracking-[0.15em] text-muted-foreground/80 mb-3 flex items-center gap-1.5">
            <Layers className="h-3.5 w-3.5 text-sky-500" />
            <span>Linha e Fabricante</span>
          </div>
          <div className="space-y-2.5 text-xs">
            <div className="flex justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <span className="text-muted-foreground">Fabricante / Marca:</span>
              <span className="font-bold text-foreground">{data?.fabricante?.trim() ? data.fabricante : "—"}</span>
            </div>
            <div className="flex justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <span className="text-muted-foreground">Linha Comercial:</span>
              <span className="font-bold text-foreground">{data?.linha?.trim() ? data.linha : "—"}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">Família de Tratamento:</span>
              <span className="font-semibold text-foreground">Premium Super Hydrophobic</span>
            </div>
          </div>
        </div>

        <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-5">
          <div className="text-[10px] font-bold uppercase tracking-[0.15em] text-muted-foreground/80 mb-3 flex items-center gap-1.5">
            <Award className="h-3.5 w-3.5 text-sky-500" />
            <span>Compatibilidade com Surfaçagem & Montagem</span>
          </div>
          <div className="space-y-2.5 text-xs">
            <div className="flex justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <span className="text-muted-foreground">Faixa Esférica Suportada:</span>
              <span className="font-bold text-foreground">+6.00 a -8.00 D</span>
            </div>
            <div className="flex justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <span className="text-muted-foreground">Faixa Cilíndrica Suportada:</span>
              <span className="font-bold text-foreground">até -4.00 D</span>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">Integração OS Laboratório:</span>
              <span className="font-semibold text-emerald-600 dark:text-emerald-400">Ativa para Pedidos Surfaçados</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
