import React from "react";
import type { ProdutoOpticoArmacao } from "@/features/registry/entities/produtos/types";

interface OpticalFrameTechnicalPanelProps {
  data?: ProdutoOpticoArmacao | null;
  className?: string;
}

function formatDimension(value?: string | number | null): string {
  if (value === null || value === undefined || value === "") {
    return "Não informado";
  }
  const str = String(value).trim().replace("mm", "").trim();
  if (!str) return "Não informado";
  const num = parseFloat(str.replace(",", "."));
  if (isNaN(num)) return str;
  return `${num.toLocaleString("pt-BR", { minimumFractionDigits: 1, maximumFractionDigits: 2 })} mm`;
}

export const OpticalFrameTechnicalPanel: React.FC<OpticalFrameTechnicalPanelProps> = ({
  data,
  className = ""
}) => {
  const dimA = formatDimension(data?.frontal);
  const dimB = formatDimension(data?.medidaB);
  const dimDBL = formatDimension(data?.ponte);
  const dimED = formatDimension(data?.ed);
  const dimHaste = formatDimension(data?.haste);

  // Materials formatting (Canonical N:N assignments prioritized, legacy fallback displayed honestly)
  const canonicalMaterials = data?.materials && data.materials.length > 0
    ? data.materials.map((m) => m.name).join(" · ")
    : null;

  const legacyMaterial = data?.material?.trim() || null;

  return (
    <div className={`space-y-6 ${className}`} data-testid="optical-frame-technical-panel">
      {/* 5 Diagram Cards com Setas Técnicas */}
      <div>
        <div className="text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-3">
          Medidas ISO Boxing & Estrutura
        </div>

        <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-5 gap-3">
          {/* Card 1: Haste */}
          <div className="rounded-xl border border-slate-200/80 bg-slate-50/50 p-3 flex flex-col items-center justify-between text-center">
            <div className="h-16 w-full flex items-center justify-center">
              <svg viewBox="0 0 100 45" className="h-12 w-auto select-none">
                <path d="M 15 15 L 85 15 C 88 15 90 18 90 22 L 90 32 C 90 35 88 38 85 38" fill="none" stroke="#334155" strokeWidth="3.5" strokeLinecap="round" />
                <path d="M 12 12 L 18 12 L 18 25 L 12 25 Z" fill="#334155" />
                <line x1="12" y1="42" x2="88" y2="42" stroke="#2563eb" strokeWidth="1.5" />
                <path d="M 16 39 L 10 42 L 16 45" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                <path d="M 84 39 L 90 42 L 84 45" fill="none" stroke="#2563eb" strokeWidth="1.5" />
              </svg>
            </div>
            <div className="w-full mt-2 border-t border-slate-200/60 pt-1 text-left flex items-baseline justify-between">
              <span className="text-[11px] text-slate-500 font-medium">Haste</span>
              <span className={`font-mono text-xs font-semibold ${dimHaste === "Não informado" ? "text-slate-400" : "text-slate-900"}`}>
                {dimHaste}
              </span>
            </div>
          </div>

          {/* Card 2: Altura/Vertical (B) */}
          <div className="rounded-xl border border-slate-200/80 bg-slate-50/50 p-3 flex flex-col items-center justify-between text-center">
            <div className="h-16 w-full flex items-center justify-center">
              <svg viewBox="0 0 80 50" className="h-12 w-auto select-none">
                <rect x="25" y="10" width="45" height="30" rx="8" fill="none" stroke="#334155" strokeWidth="2.5" />
                <line x1="12" y1="10" x2="12" y2="40" stroke="#2563eb" strokeWidth="1.5" />
                <path d="M 9 14 L 12 8 L 15 14" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                <path d="M 9 36 L 12 42 L 15 36" fill="none" stroke="#2563eb" strokeWidth="1.5" />
              </svg>
            </div>
            <div className="w-full mt-2 border-t border-slate-200/60 pt-1 text-left flex items-baseline justify-between">
              <span className="text-[11px] text-slate-500 font-medium">Altura (B)</span>
              <span className={`font-mono text-xs font-semibold ${dimB === "Não informado" ? "text-slate-400" : "text-slate-900"}`}>
                {dimB}
              </span>
            </div>
          </div>

          {/* Card 3: Ponte (DBL) */}
          <div className="rounded-xl border border-slate-200/80 bg-slate-50/50 p-3 flex flex-col items-center justify-between text-center">
            <div className="h-16 w-full flex items-center justify-center">
              <svg viewBox="0 0 100 50" className="h-12 w-auto select-none">
                <rect x="8" y="12" width="36" height="26" rx="6" fill="none" stroke="#334155" strokeWidth="2" />
                <rect x="56" y="12" width="36" height="26" rx="6" fill="none" stroke="#334155" strokeWidth="2" />
                <path d="M 44 20 C 47 17 53 17 56 20" fill="none" stroke="#334155" strokeWidth="2.5" />
                <line x1="42" y1="40" x2="58" y2="40" stroke="#2563eb" strokeWidth="1.5" />
                <path d="M 45 37 L 40 40 L 45 43" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                <path d="M 55 37 L 60 40 L 55 43" fill="none" stroke="#2563eb" strokeWidth="1.5" />
              </svg>
            </div>
            <div className="w-full mt-2 border-t border-slate-200/60 pt-1 text-left flex items-baseline justify-between">
              <span className="text-[11px] text-slate-500 font-medium">Ponte (DBL)</span>
              <span className={`font-mono text-xs font-semibold ${dimDBL === "Não informado" ? "text-slate-400" : "text-slate-900"}`}>
                {dimDBL}
              </span>
            </div>
          </div>

          {/* Card 4: Aro (A) */}
          <div className="rounded-xl border border-slate-200/80 bg-slate-50/50 p-3 flex flex-col items-center justify-between text-center">
            <div className="h-16 w-full flex items-center justify-center">
              <svg viewBox="0 0 100 50" className="h-12 w-auto select-none">
                <rect x="10" y="10" width="36" height="26" rx="6" fill="none" stroke="#334155" strokeWidth="2" />
                <rect x="54" y="10" width="36" height="26" rx="6" fill="none" stroke="#334155" strokeWidth="2" />
                <path d="M 46 18 C 48 16 52 16 54 18" fill="none" stroke="#334155" strokeWidth="2.5" />
                <line x1="8" y1="42" x2="92" y2="42" stroke="#2563eb" strokeWidth="1.5" />
                <path d="M 12 39 L 6 42 L 12 45" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                <path d="M 88 39 L 94 42 L 88 45" fill="none" stroke="#2563eb" strokeWidth="1.5" />
              </svg>
            </div>
            <div className="w-full mt-2 border-t border-slate-200/60 pt-1 text-left flex items-baseline justify-between">
              <span className="text-[11px] text-slate-500 font-medium">Aro (A)</span>
              <span className={`font-mono text-xs font-semibold ${dimA === "Não informado" ? "text-slate-400" : "text-slate-900"}`}>
                {dimA}
              </span>
            </div>
          </div>

          {/* Card 5: Diagonal Maior (ED) */}
          <div className="rounded-xl border border-slate-200/80 bg-slate-50/50 p-3 flex flex-col items-center justify-between text-center">
            <div className="h-16 w-full flex items-center justify-center">
              <svg viewBox="0 0 80 50" className="h-12 w-auto select-none">
                <rect x="18" y="8" width="44" height="34" rx="8" fill="none" stroke="#334155" strokeWidth="2.5" />
                <line x1="24" y1="36" x2="56" y2="14" stroke="#2563eb" strokeWidth="1.5" />
                <path d="M 28 37 L 22 37 L 25 31" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                <path d="M 52 13 L 58 13 L 55 19" fill="none" stroke="#2563eb" strokeWidth="1.5" />
              </svg>
            </div>
            <div className="w-full mt-2 border-t border-slate-200/60 pt-1 text-left flex items-baseline justify-between">
              <span className="text-[11px] text-slate-500 font-medium">Diagonal (ED)</span>
              <span className={`font-mono text-xs font-semibold ${dimED === "Não informado" ? "text-slate-400" : "text-slate-900"}`}>
                {dimED}
              </span>
            </div>
          </div>
        </div>
      </div>

      {/* Atributos Estruturais Ópticos */}
      <div className="border-t border-slate-100 pt-4">
        <div className="text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-3">
          Atributos Ópticos & Acabamento
        </div>

        <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
          {/* Materiais */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Material(is)</span>
            <div className="mt-0.5 text-xs font-semibold text-slate-800">
              {canonicalMaterials ? (
                <span>{canonicalMaterials}</span>
              ) : legacyMaterial ? (
                <span className="inline-flex items-center gap-1.5 flex-wrap">
                  <span>{legacyMaterial}</span>
                  <span className="text-[10px] font-medium text-amber-700 bg-amber-50 border border-amber-200/60 px-1.5 py-0.5 rounded">
                    Legado não classificado
                  </span>
                </span>
              ) : (
                <span className="text-slate-400 font-normal">Não informado</span>
              )}
            </div>
          </div>

          {/* Cor */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Cor Principal</span>
            <div className="mt-0.5 text-xs font-semibold text-slate-800">
              {data?.primaryColorName ? (
                <span>{data.primaryColorName}</span>
              ) : data?.cor?.trim() ? (
                <span className="inline-flex items-center gap-1.5 flex-wrap">
                  <span>{data.cor}</span>
                  <span className="text-[10px] font-medium text-amber-700 bg-amber-50 border border-amber-200/60 px-1.5 py-0.5 rounded">
                    Legado
                  </span>
                </span>
              ) : (
                <span className="text-slate-400 font-normal">Não informada</span>
              )}
            </div>
          </div>

          {/* Formato */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Formato</span>
            <div className="mt-0.5 text-xs font-semibold text-slate-800">
              {data?.shapeName ? (
                <span>{data.shapeName}</span>
              ) : data?.formato?.trim() ? (
                <span>{data.formato}</span>
              ) : (
                <span className="text-slate-400 font-normal">Não informado</span>
              )}
            </div>
          </div>

          {/* Montagem */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Tipo de Montagem</span>
            <div className="mt-0.5 text-xs font-semibold text-slate-800">
              {data?.mountTypeName ? (
                <span>{data.mountTypeName}</span>
              ) : (
                <span className="text-slate-400 font-normal">Não informada</span>
              )}
            </div>
          </div>

          {/* Gênero */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Gênero</span>
            <div className="mt-0.5 text-xs font-semibold text-slate-800">
              {data?.genderName ? (
                <span>{data.genderName}</span>
              ) : data?.genero?.trim() ? (
                <span>{data.genero}</span>
              ) : (
                <span className="text-slate-400 font-normal">Unissex</span>
              )}
            </div>
          </div>

          {/* Código do Fabricante */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Ref. Fabricante</span>
            <span className="block text-xs font-mono font-semibold text-slate-800 mt-0.5">
              {data?.codigoFabricante?.trim() ? data.codigoFabricante : "Não informada"}
            </span>
          </div>

          {/* Código Interno */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Cód. Interno Óptico</span>
            <span className="block text-xs font-mono font-semibold text-slate-800 mt-0.5">
              {data?.codigoInterno?.trim() ? data.codigoInterno : "—"}
            </span>
          </div>
        </div>
      </div>
    </div>
  );
};

