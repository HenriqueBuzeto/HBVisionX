import React from "react";
import { Code128Barcode } from "./Code128Barcode";
import type { OpticalServiceOrderDetail } from "@/features/optical-service-orders/types";

export interface OSEnvelopePrintProps {
  os: OpticalServiceOrderDetail;
  compact?: boolean;
}

export function formatDiopter(val?: number | null): string {
  if (val === undefined || val === null) return "0.00";
  const num = Number(val);
  const formatted = Math.abs(num).toFixed(2);
  if (num > 0) return `+${formatted}`;
  if (num < 0) return `-${formatted}`;
  return "0.00";
}

export function formatAxis(val?: number | null): string {
  if (val === undefined || val === null) return "—";
  return `${val}°`;
}

export function formatAddition(val?: number | null): string {
  if (val === undefined || val === null || val === 0) return "—";
  const num = Number(val);
  return `+${Math.abs(num).toFixed(2)}`;
}

export function formatMeasure(val?: number | null): string {
  if (val === undefined || val === null || val === 0) return "—";
  return `${Number(val).toFixed(1)} mm`;
}

export const OSEnvelopePrint: React.FC<OSEnvelopePrintProps> = ({ os, compact = false }) => {
  const rx = os.prescription;
  const frame = os.frame;
  const measurements = os.measurements;
  const lenses = os.lenses || [];
  const lab = os.labTracking;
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
      {/* CABEÇALHO OPERACIONAL */}
      <div className="border-b-2 border-black pb-3 mb-3 flex flex-col md:flex-row justify-between items-start md:items-center gap-2">
        <div>
          <div className="flex items-center gap-2">
            <span className="font-extrabold text-xl tracking-tight uppercase">HB VISION X</span>
            <span className="bg-black text-white text-xs px-2 py-0.5 rounded font-bold uppercase tracking-wider">
              ENVELOPE DE LABORATÓRIO
            </span>
          </div>
          <p className="text-xs text-zinc-600 font-medium">Ordem de Serviço Óptica • Encaminhamento de Montagem</p>
        </div>

        <div className="text-right flex flex-col items-end">
          <div className="text-2xl font-black font-mono tracking-tight">OS #{os.orderNumber}</div>
          <p className="text-xs font-semibold">
            Emissão: {anyOs.createdAt ? new Date(anyOs.createdAt).toLocaleDateString("pt-BR") : "—"}
          </p>
        </div>
      </div>

      {/* CÓDIGO DE BARRAS CANÔNICO PARA RASTREIO */}
      <div className="flex justify-center my-3 py-2 border border-dashed border-zinc-400 bg-zinc-50 print:bg-transparent">
        <Code128Barcode
          value={os.orderNumber || os.id.slice(0, 8)}
          height={compact ? 40 : 50}
          barWidth={compact ? 1.5 : 2}
        />
      </div>

      {/* DADOS DO CLIENTE E LABORATÓRIO */}
      <div className="grid grid-cols-2 gap-3 mb-3 border border-black p-2.5 rounded-sm">
        <div>
          <p className="text-[10px] uppercase font-bold text-zinc-500">Paciente / Cliente</p>
          <p className="font-bold text-sm text-black">{os.customer.name}</p>
          <p className="text-xs text-zinc-700">Doc: {os.customer.document || "Não informado"}</p>
          {(os.customer as any).phone && <p className="text-xs text-zinc-700">Tel: {(os.customer as any).phone}</p>}
        </div>
        <div>
          <p className="text-[10px] uppercase font-bold text-zinc-500">Destino / Laboratório</p>
          <p className="font-bold text-sm text-black">{lab?.externalOrderNumber ? `Lab Ext: #${lab.externalOrderNumber}` : "Laboratório Interno"}</p>
          <p className="text-xs text-zinc-700">
            Previsão Entrega: {anyOs.expectedDeliveryAt || lab?.expectedAt ? new Date(anyOs.expectedDeliveryAt || lab?.expectedAt).toLocaleDateString("pt-BR") : "Urgente / A definir"}
          </p>
          <p className="text-xs text-zinc-700">Vendedor: {os.seller.name}</p>
        </div>
      </div>

      {/* RECEITUÁRIO ÓPTICO (DIOPTRIAS OD / OE) */}
      <div className="mb-3">
        <div className="bg-black text-white px-2 py-1 text-xs font-bold uppercase tracking-wider flex justify-between">
          <span>Grade Dioptria (Prescrição Óptica)</span>
          {rx?.prescriberName && <span>Médico/Optom: {rx.prescriberName} (Reg: {rx.prescriberRegistration || "—"})</span>}
        </div>
        <table className="w-full border-collapse border border-black text-center text-xs mt-1">
          <thead>
            <tr className="bg-zinc-100 font-bold border-b border-black">
              <th className="border border-black p-1.5 w-14">Olho</th>
              <th className="border border-black p-1.5">Esférico</th>
              <th className="border border-black p-1.5">Cilíndrico</th>
              <th className="border border-black p-1.5">Eixo</th>
              <th className="border border-black p-1.5">Adição</th>
              <th className="border border-black p-1.5">DNP</th>
              <th className="border border-black p-1.5">Altura</th>
            </tr>
          </thead>
          <tbody>
            <tr className="border-b border-black font-semibold">
              <td className="border border-black p-1.5 font-bold bg-zinc-50">OD</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatDiopter(rx?.rightEye?.sphere)}</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatDiopter(rx?.rightEye?.cylinder)}</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatAxis(rx?.rightEye?.axis)}</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatAddition(rx?.rightEye?.addition)}</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatMeasure(measurements?.dnpRight)}</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatMeasure(measurements?.rightHeight)}</td>
            </tr>
            <tr className="font-semibold">
              <td className="border border-black p-1.5 font-bold bg-zinc-50">OE</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatDiopter(rx?.leftEye?.sphere)}</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatDiopter(rx?.leftEye?.cylinder)}</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatAxis(rx?.leftEye?.axis)}</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatAddition(rx?.leftEye?.addition)}</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatMeasure(measurements?.dnpLeft)}</td>
              <td className="border border-black p-1.5 font-mono text-sm">{formatMeasure(measurements?.leftHeight)}</td>
            </tr>
          </tbody>
        </table>
      </div>

      {/* ARMAÇÃO & ESPECIFICAÇÃO DE LENTES */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-3 mb-3">
        {/* ARMAÇÃO */}
        <div className="border border-black p-2 rounded-sm">
          <p className="text-[10px] uppercase font-bold text-zinc-500 border-b border-zinc-300 pb-1 mb-1">
            Armação & Montagem
          </p>
          <div className="space-y-0.5 text-xs">
            <p><strong>Tipo:</strong> {frame?.source === "CUSTOMER_OWNED" ? "Armação Própria do Cliente" : "Armação da Loja"}</p>
            <p><strong>Marca/Mod:</strong> {frame?.brand || "—"} {frame?.model || ""}</p>
            <p><strong>Cor/Ref:</strong> {frame?.color || "—"} {frame?.reference ? `(${frame.reference})` : ""}</p>
            <p><strong>Aro / Ponte / Haste:</strong> {frame?.measureA || "—"} / {frame?.dbl || "—"} / {frame?.templeLength || "—"} mm</p>
          </div>
        </div>

        {/* LENTES */}
        <div className="border border-black p-2 rounded-sm">
          <p className="text-[10px] uppercase font-bold text-zinc-500 border-b border-zinc-300 pb-1 mb-1">
            Especificação de Lentes
          </p>
          <div className="space-y-1 text-xs">
            <div>
              <span className="font-bold">OD:</span> {rightLens ? `${rightLens.manufacturer || ""} ${rightLens.line || ""} ${rightLens.design || ""} (${rightLens.treatment || "Sem trat."})` : "Conforme pedido"}
            </div>
            <div>
              <span className="font-bold">OE:</span> {leftLens ? `${leftLens.manufacturer || ""} ${leftLens.line || ""} ${leftLens.design || ""} (${leftLens.treatment || "Sem trat."})` : "Conforme pedido"}
            </div>
            {(rightLens?.refractiveIndex || leftLens?.refractiveIndex) && (
              <p className="text-zinc-600"><strong>Índice Refração:</strong> {rightLens?.refractiveIndex || leftLens?.refractiveIndex}</p>
            )}
          </div>
        </div>
      </div>

      {/* OBSERVAÇÕES TÉCNICAS (SEM CUSTOS / MARGENS FINANCEIRAS) */}
      <div className="border border-black p-2 rounded-sm mb-3">
        <p className="text-[10px] uppercase font-bold text-zinc-500 mb-0.5">Observações Técnicas de Laboratório</p>
        <p className="text-xs text-zinc-800 italic min-h-[24px]">
          {anyOs.technicalNotes || anyOs.commercialNotes || rx?.notes || "Nenhuma observação técnica adicional registrada."}
        </p>
      </div>

      {/* PROTOCOLO DE CONFERÊNCIA / ASSINATURA */}
      <div className="border-t border-dashed border-black pt-3 mt-4 grid grid-cols-2 gap-4 text-center text-xs">
        <div>
          <div className="border-b border-black w-4/5 mx-auto mb-1 mt-6"></div>
          <p className="font-semibold">Responsável pela Montagem / Laboratório</p>
          <p className="text-[10px] text-zinc-500">Data: ____/____/________</p>
        </div>
        <div>
          <div className="border-b border-black w-4/5 mx-auto mb-1 mt-6"></div>
          <p className="font-semibold">Conferência Final / Ótica</p>
          <p className="text-[10px] text-zinc-500">Data: ____/____/________</p>
        </div>
      </div>
    </div>
  );
};
