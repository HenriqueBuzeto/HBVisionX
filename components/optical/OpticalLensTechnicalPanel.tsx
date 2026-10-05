import React from "react";
import type { ProdutoOpticoLente } from "@/features/registry/entities/produtos/types";

interface OpticalLensTechnicalPanelProps {
  data?: ProdutoOpticoLente | null;
  className?: string;
}

const CANONICAL_TREATMENT_LABELS: Record<string, string> = {
  ANTI_REFLECTIVE: "Antirreflexo",
  BLUE_FILTER: "Filtro Azul",
  PHOTOSENSITIVE: "Fotossensível",
  POLARIZED: "Polarizado",
  UV_PROTECTION: "Proteção UV",
  TINTING: "Coloração / Solar"
};

export const OpticalLensTechnicalPanel: React.FC<OpticalLensTechnicalPanelProps> = ({
  data,
  className = ""
}) => {
  const treatmentsList = data?.treatments && data.treatments.length > 0
    ? data.treatments.map((t) => t.name).join(" · ")
    : null;

  return (
    <div className={`space-y-6 ${className}`} data-testid="optical-lens-technical-panel">
      {/* Especificação Técnica da Lente */}
      <div>
        <div className="text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-3">
          Especificações Ópticas de Lente
        </div>

        <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
          {/* Fabricante */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Fabricante</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.manufacturerName || data?.fabricante || "Não informado"}
            </span>
          </div>

          {/* Linha */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Linha Comercial</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.lineName || data?.linha || "Não informada"}
            </span>
          </div>

          {/* Design */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Design Óptico</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.designName || data?.tipoLente?.toUpperCase() || "Monofocal"}
            </span>
          </div>

          {/* Material */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Material da Lente</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.materialName || data?.material || "Resina"}
            </span>
          </div>

          {/* Índice de Refração */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Índice de Refração</span>
            <span className="block text-xs font-mono font-semibold text-slate-800 mt-0.5">
              {data?.refractiveIndexValue
                ? data.refractiveIndexValue.toFixed(2)
                : data?.refractiveIndexLabel || data?.indice || "1.50"}
            </span>
          </div>

          {/* Garantia */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Garantia de Fábrica</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.garantiaMeses ? `${data.garantiaMeses} meses` : "Padrão do fabricante"}
            </span>
          </div>

          {/* Laboratório */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Laboratório Sugerido</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.laboratorio || "—"}
            </span>
          </div>

          {/* Prazo */}
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Prazo de Confecção</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.prazoDias ? `${data.prazoDias} dias úteis` : "—"}
            </span>
          </div>
        </div>
      </div>

      {/* Tratamentos & Tecnologias */}
      <div className="border-t border-slate-100 pt-4">
        <div className="text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-3">
          Tratamentos & Coberturas Ativas
        </div>

        <div className="grid grid-cols-2 md:grid-cols-4 gap-3">
          {/* Tratamentos Canônicos N:N */}
          <div className="md:col-span-2 border border-slate-200/80 rounded-xl bg-slate-50/50 p-3">
            <span className="text-[11px] text-slate-500 font-medium block">Tratamentos Registrados (N:N)</span>
            <div className="mt-1 text-xs font-semibold text-slate-800">
              {treatmentsList ? (
                <div className="flex flex-wrap gap-1.5 mt-1">
                  {data?.treatments?.map((t) => (
                    <span
                      key={t.id}
                      className="inline-flex items-center px-2 py-0.5 rounded-full text-[11px] font-medium bg-blue-50 text-blue-700 border border-blue-200/60"
                    >
                      {t.name}
                      {t.category && CANONICAL_TREATMENT_LABELS[t.category] && (
                        <span className="ml-1 text-[9px] text-blue-500">
                          ({CANONICAL_TREATMENT_LABELS[t.category]})
                        </span>
                      )}
                    </span>
                  ))}
                </div>
              ) : (
                <span className="text-slate-400 font-normal">Nenhum tratamento cadastrado</span>
              )}
            </div>
          </div>

          {/* Antirreflexo */}
          <div className="border border-slate-200/80 rounded-xl bg-slate-50/50 p-3">
            <span className="text-[11px] text-slate-500 font-medium block">Antirreflexo</span>
            <span className={`text-xs font-semibold mt-1 block ${
              data?.antirreflexo === true ? "text-emerald-700" :
              data?.antirreflexo === false ? "text-slate-600" : "text-slate-400 font-normal"
            }`}>
              {data?.antirreflexo === true ? "Sim" : data?.antirreflexo === false ? "Não" : "Não informado"}
            </span>
          </div>

          {/* Filtro Azul */}
          <div className="border border-slate-200/80 rounded-xl bg-slate-50/50 p-3">
            <span className="text-[11px] text-slate-500 font-medium block">Filtro Azul</span>
            <span className={`text-xs font-semibold mt-1 block ${
              data?.luzAzul === true ? "text-emerald-700" :
              data?.luzAzul === false ? "text-slate-600" : "text-slate-400 font-normal"
            }`}>
              {data?.luzAzul === true ? "Sim" : data?.luzAzul === false ? "Não" : "Não informado"}
            </span>
          </div>

          {/* Fotossensível */}
          <div className="border border-slate-200/80 rounded-xl bg-slate-50/50 p-3">
            <span className="text-[11px] text-slate-500 font-medium block">Fotossensível</span>
            <span className={`text-xs font-semibold mt-1 block ${
              data?.fotossensivel === true ? "text-emerald-700" :
              data?.fotossensivel === false ? "text-slate-600" : "text-slate-400 font-normal"
            }`}>
              {data?.fotossensivel === true ? "Sim" : data?.fotossensivel === false ? "Não" : "Não informado"}
            </span>
          </div>

          {/* Polarizada */}
          <div className="border border-slate-200/80 rounded-xl bg-slate-50/50 p-3">
            <span className="text-[11px] text-slate-500 font-medium block">Polarizada</span>
            <span className={`text-xs font-semibold mt-1 block ${
              data?.polarizada === true ? "text-emerald-700" :
              data?.polarizada === false ? "text-slate-600" : "text-slate-400 font-normal"
            }`}>
              {data?.polarizada === true ? "Sim" : data?.polarizada === false ? "Não" : "Não informado"}
            </span>
          </div>
        </div>
      </div>
    </div>
  );
};
