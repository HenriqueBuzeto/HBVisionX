import React from "react";
import type { ProdutoOpticoLenteContato } from "@/features/registry/entities/produtos/types";

interface OpticalContactLensTechnicalPanelProps {
  data?: ProdutoOpticoLenteContato | null;
  className?: string;
}

export const OpticalContactLensTechnicalPanel: React.FC<OpticalContactLensTechnicalPanelProps> = ({
  data,
  className = ""
}) => {
  return (
    <div className={`space-y-6 ${className}`} data-testid="optical-contact-lens-technical-panel">
      <div>
        <div className="text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-3">
          Especificações de Lente de Contato
        </div>

        <div className="grid grid-cols-2 md:grid-cols-3 gap-4">
          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Curvatura Base (BC)</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.curvatura?.trim() ? data.curvatura : "Não informada"}
            </span>
          </div>

          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Diâmetro (DIA)</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.diametro?.trim() ? data.diametro : "Não informado"}
            </span>
          </div>

          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Descarte / Regime de Uso</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.descarte?.trim() ? data.descarte : "Mensal"}
            </span>
          </div>

          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Grau / Dioptria</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.grau?.trim() ? data.grau : "Plano / Sob encomenda"}
            </span>
          </div>

          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Material</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.material?.trim() ? data.material : "Silicone Hidrogel"}
            </span>
          </div>

          <div className="border-b border-slate-200/70 pb-1.5">
            <span className="block text-[11px] text-slate-400 font-medium">Hidratação (%)</span>
            <span className="block text-xs font-semibold text-slate-800 mt-0.5">
              {data?.hidratacao?.trim() ? data.hidratacao : "Não informada"}
            </span>
          </div>
        </div>
      </div>
    </div>
  );
};
