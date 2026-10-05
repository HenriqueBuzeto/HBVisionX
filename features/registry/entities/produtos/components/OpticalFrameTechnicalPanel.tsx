"use client";

import React from "react";
import type { ProdutoOpticoArmacao } from "@/features/registry/entities/produtos/types";
import { Eye, Ruler, Glasses, Shield } from "lucide-react";

interface OpticalFrameTechnicalPanelProps {
  data?: ProdutoOpticoArmacao | null;
  sku?: string;
}

export function OpticalFrameTechnicalPanel({ data, sku }: OpticalFrameTechnicalPanelProps) {
  if (!data) {
    return (
      <div className="rounded-xl border border-dashed border-border/80 bg-muted/20 p-8 text-center">
        <p className="text-sm font-medium text-muted-foreground">
          Especificação técnica de armação não cadastrada para este produto.
        </p>
      </div>
    );
  }

  const frontalA = data.frontal ? `${data.frontal} mm` : "Não informado";
  const verticalB = data.medidaB ? `${data.medidaB} mm` : "Não informado";
  const ponteDbl = data.ponte ? `${data.ponte} mm` : "Não informado";
  const hasteTemple = data.haste ? `${data.haste} mm` : "Não informado";
  const edDiagonal = data.ed ? `${data.ed} mm` : "Não informado";

  return (
    <div className="space-y-6">
      {/* Visual SVG Scheme Box */}
      <div className="relative overflow-hidden rounded-3xl border border-black/[0.08] dark:border-white/[0.08] bg-gradient-to-br from-white/90 via-slate-50/50 to-orange-50/30 dark:from-white/[0.04] dark:via-transparent dark:to-orange-950/10 p-6 shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-4 border-b border-black/[0.04] dark:border-white/[0.04] pb-4">
          <div className="flex items-center gap-2.5">
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-orange-500/10 text-orange-600 dark:text-orange-400 font-bold">
              <Glasses className="h-5 w-5" />
            </div>
            <div>
              <h3 className="text-sm font-bold text-foreground">Diagrama Técnico de Medidas Ópticas (Aro / Caixa)</h3>
              <p className="text-xs text-muted-foreground">Padrão Boxing System ISO 8624 / ABNT para armações e montagem em laboratório</p>
            </div>
          </div>
          <div className="inline-flex items-center gap-1.5 rounded-full border border-orange-500/20 bg-orange-500/10 px-3 py-1 text-xs font-bold text-orange-600 dark:text-orange-400">
            <span>Aro {data?.frontal || "—"} ▫ Ponte {data?.ponte || "—"} ▫ Haste {data?.haste || "—"}</span>
          </div>
        </div>

        {/* SVG Diagram */}
        <div className="my-6 flex justify-center items-center py-2">
          <div className="relative w-full max-w-2xl">
            <svg role="img" aria-label="Diagrama técnico ilustrativo" viewBox="0 0 680 260" className="w-full h-auto drop-shadow-sm select-none" xmlns="http://www.w3.org/2000/svg">
              {/* Background grid dots subtle */}
              <defs>
                <pattern id="grid" width="20" height="20" patternUnits="userSpaceOnUse">
                  <circle cx="2" cy="2" r="1" className="fill-black/[0.04] dark:fill-white/[0.04]" />
                </pattern>
              </defs>
              <rect width="680" height="260" fill="url(#grid)" rx="16" />

              {/* Left Lens Boxing (Aro A x B) */}
              <rect x="70" y="60" width="210" height="130" rx="20" className="fill-white/60 dark:fill-black/30 stroke-muted-foreground/30 stroke-[1.5] stroke-dasharray-[4,4]" />
              {/* Left Lens Realistic Outline */}
              <path d="M 80 85 C 100 65, 230 65, 260 85 C 285 110, 275 160, 245 180 C 210 195, 110 195, 85 175 C 65 150, 65 105, 80 85 Z" className="fill-orange-500/[0.06] dark:fill-orange-400/[0.08] stroke-orange-500/70 dark:stroke-orange-400/80 stroke-[2.5]" />

              {/* Diagonal ED Dimension line in Left Lens */}
              <line x1="85" y1="175" x2="260" y2="85" className="stroke-indigo-500/80 stroke-[1.5] stroke-dasharray-[3,3]" />
              <circle cx="172.5" cy="130" r="14" className="fill-indigo-600 text-white" />
              <text x="172.5" y="134" textAnchor="middle" className="text-[10px] font-bold fill-white">ED</text>

              {/* Bridge (Ponte DBL) */}
              <path d="M 270 100 Q 340 75 410 100" className="fill-none stroke-amber-500 stroke-[3]" />
              <line x1="280" y1="50" x2="400" y2="50" className="stroke-amber-600 dark:stroke-amber-400 stroke-[1.5]" />
              <line x1="280" y1="45" x2="280" y2="55" className="stroke-amber-600 dark:stroke-amber-400 stroke-[1.5]" />
              <line x1="400" y1="45" x2="400" y2="55" className="stroke-amber-600 dark:stroke-amber-400 stroke-[1.5]" />
              <rect x="315" y="40" width="50" height="20" rx="6" className="fill-amber-600 text-white" />
              <text x="340" y="54" textAnchor="middle" className="text-[10px] font-bold fill-white">DBL</text>

              {/* Right Lens Boxing */}
              <rect x="400" y="60" width="210" height="130" rx="20" className="fill-white/60 dark:fill-black/30 stroke-muted-foreground/30 stroke-[1.5] stroke-dasharray-[4,4]" />
              {/* Right Lens Realistic Outline */}
              <path d="M 420 85 C 450 65, 580 65, 600 85 C 615 105, 615 150, 595 175 C 570 195, 470 195, 435 180 C 405 160, 395 110, 420 85 Z" className="fill-orange-500/[0.06] dark:fill-orange-400/[0.08] stroke-orange-500/70 dark:stroke-orange-400/80 stroke-[2.5]" />

              {/* Width A Dimension Indicator (Aro A) */}
              <line x1="70" y1="210" x2="280" y2="210" className="stroke-emerald-600 dark:stroke-emerald-400 stroke-[1.5]" />
              <line x1="70" y1="205" x2="70" y2="215" className="stroke-emerald-600 dark:stroke-emerald-400 stroke-[1.5]" />
              <line x1="280" y1="205" x2="280" y2="215" className="stroke-emerald-600 dark:stroke-emerald-400 stroke-[1.5]" />
              <rect x="150" y="200" width="50" height="20" rx="6" className="fill-emerald-600 text-white" />
              <text x="175" y="214" textAnchor="middle" className="text-[10px] font-bold fill-white">A (Aro)</text>

              {/* Height B Dimension Indicator */}
              <line x1="45" y1="60" x2="45" y2="190" className="stroke-blue-600 dark:stroke-blue-400 stroke-[1.5]" />
              <line x1="40" y1="60" x2="50" y2="60" className="stroke-blue-600 dark:stroke-blue-400 stroke-[1.5]" />
              <line x1="40" y1="190" x2="50" y2="190" className="stroke-blue-600 dark:stroke-blue-400 stroke-[1.5]" />
              <rect x="25" y="115" width="40" height="20" rx="6" className="fill-blue-600 text-white" />
              <text x="45" y="129" textAnchor="middle" className="text-[10px] font-bold fill-white">B</text>

              {/* Temple Length / Haste dimension (Lateral Right) */}
              <path d="M 605 90 L 655 80" className="stroke-violet-600 dark:stroke-violet-400 stroke-[2.5] stroke-linecap-round" />
              <rect x="610" y="95" width="65" height="20" rx="6" className="fill-violet-600 text-white" />
              <text x="642" y="109" textAnchor="middle" className="text-[9px] font-bold fill-white">Haste (Temple)</text>
            </svg>
          </div>
        </div>

        {/* 5 Dimensional Badges Grid */}
        <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-3 pt-4 border-t border-black/[0.04] dark:border-white/[0.04]">
          <div className="rounded-2xl border border-emerald-500/20 bg-emerald-500/[0.04] p-3.5 text-center">
            <div className="text-[10px] font-bold uppercase tracking-wider text-emerald-700 dark:text-emerald-400">A — Aro (Largura)</div>
            <div className="mt-1 text-lg font-black text-foreground">{frontalA}</div>
            <span className="text-[9.5px] text-muted-foreground">Largura horizontal</span>
          </div>

          <div className="rounded-2xl border border-blue-500/20 bg-blue-500/[0.04] p-3.5 text-center">
            <div className="text-[10px] font-bold uppercase tracking-wider text-blue-700 dark:text-blue-400">B — Altura</div>
            <div className="mt-1 text-lg font-black text-foreground">{verticalB}</div>
            <span className="text-[9.5px] text-muted-foreground">Altura vertical</span>
          </div>

          <div className="rounded-2xl border border-amber-500/20 bg-amber-500/[0.04] p-3.5 text-center">
            <div className="text-[10px] font-bold uppercase tracking-wider text-amber-700 dark:text-amber-400">DBL — Ponte</div>
            <div className="mt-1 text-lg font-black text-foreground">{ponteDbl}</div>
            <span className="text-[9.5px] text-muted-foreground">Distância entre lentes</span>
          </div>

          <div className="rounded-2xl border border-violet-500/20 bg-violet-500/[0.04] p-3.5 text-center">
            <div className="text-[10px] font-bold uppercase tracking-wider text-violet-700 dark:text-violet-400">Haste</div>
            <div className="mt-1 text-lg font-black text-foreground">{hasteTemple}</div>
            <span className="text-[9.5px] text-muted-foreground">Comprimento total</span>
          </div>

          <div className="rounded-2xl border border-indigo-500/20 bg-indigo-500/[0.04] p-3.5 text-center col-span-2 sm:col-span-1">
            <div className="text-[10px] font-bold uppercase tracking-wider text-indigo-700 dark:text-indigo-400">ED — Diagonal Efetiva</div>
            <div className="mt-1 text-lg font-black text-foreground">{edDiagonal}</div>
            <span className="text-[9.5px] text-muted-foreground">Maior diâmetro</span>
          </div>
        </div>
      </div>

      {/* Frame Styling Attributes */}
      <div className="grid gap-4 lg:grid-cols-3">
        <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-5">
          <div className="text-[10px] font-bold uppercase tracking-[0.15em] text-muted-foreground/80 mb-3 flex items-center gap-1.5">
            <Eye className="h-3.5 w-3.5 text-orange-500" />
            <span>Design & Estilo</span>
          </div>
          <div className="space-y-2.5 text-xs">
            <div className="flex justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <span className="text-muted-foreground">Formato do Aro:</span>
              <span className="font-bold text-foreground capitalize">{data?.formato?.trim() ? data.formato : "—"}</span>
            </div>
            <div className="flex justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <span className="text-muted-foreground">Gênero / Público:</span>
              <span className="font-bold text-foreground capitalize">{data?.genero?.trim() ? data.genero : "Unissex"}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">Cor / Acabamento:</span>
              <span className="font-bold text-foreground">{data?.cor?.trim() ? data.cor : "—"}</span>
            </div>
          </div>
        </div>

        <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-5">
          <div className="text-[10px] font-bold uppercase tracking-[0.15em] text-muted-foreground/80 mb-3 flex items-center gap-1.5">
            <Shield className="h-3.5 w-3.5 text-orange-500" />
            <span>Material & Estrutura</span>
          </div>
          <div className="space-y-2.5 text-xs">
            <div className="flex justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <span className="text-muted-foreground">Material Predominante:</span>
              <span className="font-bold text-foreground">{data?.material?.trim() ? data.material : "—"}</span>
            </div>
            <div className="flex justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <span className="text-muted-foreground">Tipo de Montagem:</span>
              <span className="font-semibold text-foreground">Aro Fechado / Parafuso</span>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">Plaquetas:</span>
              <span className="font-semibold text-foreground">Injetadas no Acetato</span>
            </div>
          </div>
        </div>

        <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-5">
          <div className="text-[10px] font-bold uppercase tracking-[0.15em] text-muted-foreground/80 mb-3 flex items-center gap-1.5">
            <Ruler className="h-3.5 w-3.5 text-orange-500" />
            <span>Rastreabilidade Fabricante</span>
          </div>
          <div className="space-y-2.5 text-xs">
            <div className="flex justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <span className="text-muted-foreground">Código de Fábrica:</span>
              <span className="font-bold text-foreground font-mono">{data?.codigoFabricante?.trim() ? data.codigoFabricante : "—"}</span>
            </div>
            <div className="flex justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <span className="text-muted-foreground">Código Interno Lab:</span>
              <span className="font-bold text-foreground font-mono">{data?.codigoInterno?.trim() ? data.codigoInterno : (sku || "—")}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">Compatibilidade OS:</span>
              <span className="font-semibold text-emerald-600 dark:text-emerald-400">100% Integrado OS Óptica</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
