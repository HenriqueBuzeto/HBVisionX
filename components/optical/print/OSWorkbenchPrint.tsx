import React from "react";
import { Code128Barcode } from "./Code128Barcode";
import { formatDiopter, formatAxis, formatAddition, formatMeasure } from "./OSEnvelopePrint";
import type { OpticalServiceOrderDetail } from "@/features/optical-service-orders/types";

export interface OSWorkbenchPrintProps {
  os: OpticalServiceOrderDetail;
  compact?: boolean;
}

export const OSWorkbenchPrint: React.FC<OSWorkbenchPrintProps> = ({ os, compact = false }) => {
  const rx = os.prescription;
  const frame = os.frame;
  const measurements = os.measurements;
  const lenses = os.lenses || [];
  const anyOs = os as any;

  const rightLens = lenses.find((l) => (l.eye as string) === "RIGHT" || (l.eye as string) === "OD" || (l.eye as string) === "BOTH");
  const leftLens = lenses.find((l) => (l.eye as string) === "LEFT" || (l.eye as string) === "OE" || (l.eye as string) === "BOTH");

  return (
    <div
      className={`bg-white text-black font-sans leading-tight print:p-0 ${
        compact ? "w-[80mm] p-2 text-xs" : "w-full max-w-[210mm] p-6 text-sm mx-auto"
      }`}
      style={{ color: "#000", backgroundColor: "#fff" }}
    >
      {/* CABEÇALHO TÉCNICO DE BANCADA */}
      <div className="border-b-4 border-black pb-3 mb-3 flex flex-col md:flex-row justify-between items-start md:items-center gap-2">
        <div>
          <div className="flex items-center gap-2">
            <span className="font-black text-2xl tracking-tighter uppercase">FICHA TÉCNICA DE BANCADA</span>
            <span className="bg-amber-400 text-black border border-black text-xs px-2 py-0.5 rounded font-black uppercase">
              USO TÉCNICO / SURFAÇAGEM & MONTAGEM
            </span>
          </div>
          <p className="text-xs text-zinc-700 font-semibold mt-0.5">
            Cliente: <strong>{os.customer.name}</strong> • OS #{os.orderNumber}
          </p>
        </div>

        <div className="text-right flex flex-col items-end">
          <Code128Barcode
            value={os.orderNumber || os.id.slice(0, 8)}
            height={36}
            barWidth={1.5}
            showText={false}
          />
          <span className="font-mono text-xs font-bold mt-0.5">#{os.orderNumber}</span>
        </div>
      </div>

      {/* PAINEL CRÍTICO: DIOPTRIAS FORMATADAS (+/-) E EIXOS COM DESTAQUE VISUAL */}
      <div className="mb-4">
        <div className="bg-zinc-900 text-white px-3 py-1.5 text-xs font-bold uppercase tracking-wider flex justify-between items-center">
          <span>PARÂMETROS DIÓPTRICOS & CENTRALIZAÇÃO PUPILAR</span>
          <span className="text-[11px] text-zinc-300 font-normal">Tolerância ABNT NBR ISO 21987</span>
        </div>

        <table className="w-full border-collapse border-2 border-black text-center mt-1">
          <thead>
            <tr className="bg-zinc-200 text-black font-extrabold text-xs border-b-2 border-black">
              <th className="border-r-2 border-black p-2 w-16">OLHO</th>
              <th className="border-r border-black p-2 bg-blue-50/50">ESFÉRICO (ESF)</th>
              <th className="border-r border-black p-2 bg-amber-50/50">CILÍNDRICO (CIL)</th>
              <th className="border-r border-black p-2 bg-emerald-50/50">EIXO (°)</th>
              <th className="border-r border-black p-2">ADIÇÃO (ADD)</th>
              <th className="border-r border-black p-2 bg-purple-50/50">DNP (mm)</th>
              <th className="p-2 bg-pink-50/50">ALTURA (ALT)</th>
            </tr>
          </thead>
          <tbody>
            <tr className="border-b-2 border-black font-mono text-base font-bold">
              <td className="border-r-2 border-black p-2 bg-zinc-100 font-sans font-black text-lg">OD</td>
              <td className="border-r border-black p-2 text-xl font-black bg-blue-50/30">
                {formatDiopter(rx?.rightEye?.sphere)}
              </td>
              <td className="border-r border-black p-2 text-xl font-black bg-amber-50/30">
                {formatDiopter(rx?.rightEye?.cylinder)}
              </td>
              <td className="border-r border-black p-2 text-xl font-black bg-emerald-50/30">
                {formatAxis(rx?.rightEye?.axis)}
              </td>
              <td className="border-r border-black p-2 text-lg">
                {formatAddition(rx?.rightEye?.addition)}
              </td>
              <td className="border-r border-black p-2 text-lg bg-purple-50/30 font-black">
                {formatMeasure(measurements?.dnpRight)}
              </td>
              <td className="p-2 text-lg bg-pink-50/30 font-black">
                {formatMeasure(measurements?.rightHeight)}
              </td>
            </tr>

            <tr className="font-mono text-base font-bold">
              <td className="border-r-2 border-black p-2 bg-zinc-100 font-sans font-black text-lg">OE</td>
              <td className="border-r border-black p-2 text-xl font-black bg-blue-50/30">
                {formatDiopter(rx?.leftEye?.sphere)}
              </td>
              <td className="border-r border-black p-2 text-xl font-black bg-amber-50/30">
                {formatDiopter(rx?.leftEye?.cylinder)}
              </td>
              <td className="border-r border-black p-2 text-xl font-black bg-emerald-50/30">
                {formatAxis(rx?.leftEye?.axis)}
              </td>
              <td className="border-r border-black p-2 text-lg">
                {formatAddition(rx?.leftEye?.addition)}
              </td>
              <td className="border-r border-black p-2 text-lg bg-purple-50/30 font-black">
                {formatMeasure(measurements?.dnpLeft)}
              </td>
              <td className="p-2 text-lg bg-pink-50/30 font-black">
                {formatMeasure(measurements?.leftHeight)}
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      {/* MEDIDAS ADICIONAIS DE ARMAÇÃO E MONTAGEM */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-3 mb-4">
        {/* ARMAÇÃO & COTAS */}
        <div className="border border-black p-2.5 rounded-sm col-span-2">
          <p className="text-[10px] uppercase font-bold text-zinc-600 border-b border-zinc-200 pb-1 mb-2">
            Geometria da Armação & Gabarito (Box System)
          </p>
          <div className="grid grid-cols-2 gap-2 text-xs">
            <div>
              <p><strong>Modelo:</strong> {frame?.brand || "—"} {frame?.model || ""}</p>
              <p><strong>Cor / Ref:</strong> {frame?.color || "—"} {frame?.reference ? `(${frame.reference})` : ""}</p>
              <p><strong>Material:</strong> {frame?.material || "Acetato / Metal / Outro"}</p>
            </div>
            <div className="border-l border-zinc-300 pl-2">
              <p><strong>Aro Maior (A):</strong> {frame?.measureA ? `${frame.measureA} mm` : "—"}</p>
              <p><strong>Aro Menor (B):</strong> {frame?.measureB ? `${frame.measureB} mm` : "—"}</p>
              <p><strong>Ponte (DBL):</strong> {frame?.dbl ? `${frame.dbl} mm` : "—"}</p>
              <p><strong>Haste:</strong> {frame?.templeLength ? `${frame.templeLength} mm` : "—"}</p>
            </div>
          </div>
        </div>

        {/* CONTROLE DE TOLERÂNCIA */}
        <div className="border border-black p-2.5 rounded-sm bg-zinc-50 print:bg-transparent">
          <p className="text-[10px] uppercase font-bold text-zinc-600 border-b border-zinc-200 pb-1 mb-2">
            Checklist de Bancada
          </p>
          <div className="space-y-1 text-xs">
            <label className="flex items-center gap-1.5 cursor-pointer">
              <input type="checkbox" className="h-3.5 w-3.5 border-black rounded" />
              <span>Conferência de Eixo / Lensômetro</span>
            </label>
            <label className="flex items-center gap-1.5 cursor-pointer">
              <input type="checkbox" className="h-3.5 w-3.5 border-black rounded" />
              <span>Bisellamento & Encaixe no Aro</span>
            </label>
            <label className="flex items-center gap-1.5 cursor-pointer">
              <input type="checkbox" className="h-3.5 w-3.5 border-black rounded" />
              <span>Alinhamento 4 Pontos / Hastes</span>
            </label>
            <label className="flex items-center gap-1.5 cursor-pointer">
              <input type="checkbox" className="h-3.5 w-3.5 border-black rounded" />
              <span>Limpeza & Ausência de Riscos</span>
            </label>
          </div>
        </div>
      </div>

      {/* BLOCO DE ESPECIFICAÇÃO DAS LENTES */}
      <div className="border border-black p-2.5 rounded-sm mb-4">
        <p className="text-[10px] uppercase font-bold text-zinc-600 border-b border-zinc-200 pb-1 mb-2">
          Especificação das Lentes Selecionadas
        </p>
        <div className="grid grid-cols-2 gap-4 text-xs">
          <div>
            <span className="font-bold underline">Olho Direito (OD):</span>
            <p className="font-semibold text-black mt-0.5">
              {rightLens ? `${rightLens.manufacturer || ""} ${rightLens.line || ""} - ${rightLens.design || ""}` : "Conforme pedido de venda"}
            </p>
            <p className="text-zinc-600">Tratamento: {rightLens?.treatment || "Nenhum"}</p>
            <p className="text-zinc-600">Índice: {rightLens?.refractiveIndex || "1.50"}</p>
          </div>
          <div>
            <span className="font-bold underline">Olho Esquerdo (OE):</span>
            <p className="font-semibold text-black mt-0.5">
              {leftLens ? `${leftLens.manufacturer || ""} ${leftLens.line || ""} - ${leftLens.design || ""}` : "Conforme pedido de venda"}
            </p>
            <p className="text-zinc-600">Tratamento: {leftLens?.treatment || "Nenhum"}</p>
            <p className="text-zinc-600">Índice: {leftLens?.refractiveIndex || "1.50"}</p>
          </div>
        </div>
      </div>

      {/* NOTAS E ORIENTAÇÕES ESPECIAIS DE MONTAGEM */}
      {(anyOs.technicalNotes || rx?.notes) && (
        <div className="border-2 border-black p-2 rounded-sm mb-4 bg-amber-50/40 print:bg-transparent">
          <p className="text-[10px] uppercase font-bold text-black">Instruções Especiais do Óptico Responsável:</p>
          <p className="text-xs font-semibold text-zinc-900 mt-0.5">{anyOs.technicalNotes || rx?.notes}</p>
        </div>
      )}

      {/* ASSINATURA DO TÉCNICO DE MONTAGEM */}
      <div className="border-t-2 border-black pt-3 mt-6 flex justify-between items-center text-xs">
        <div>
          <span className="font-bold">Montador / Responsável:</span> ____________________________________
        </div>
        <div>
          <span className="font-bold">Visto de Liberação:</span> [ &nbsp; ] Aprovado &nbsp; [ &nbsp; ] Reprovado
        </div>
        <div>
          <span className="font-bold">Data:</span> ____/____/________
        </div>
      </div>
    </div>
  );
};
