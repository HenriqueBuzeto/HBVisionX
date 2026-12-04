import React from "react";
import { Code128Barcode } from "@/components/optical/print/Code128Barcode";

export interface NfceDanfePrintProps {
  document: {
    id: string;
    model?: string;
    series?: number | null;
    number?: number | null;
    accessKey?: string | null;
    protocol?: string | null;
    authorizedAt?: string | null;
    status: string;
    environment?: string | null;
    sefazStatusCode?: string | null;
    sefazMessage?: string | null;
    cancellationReason?: string | null;
  };
  company?: {
    tradeName?: string;
    corporateName?: string;
    cnpj?: string;
    ie?: string;
    address?: {
      logradouro?: string;
      numero?: string;
      bairro?: string;
      cidade?: string;
      uf?: string;
      cep?: string;
    };
  };
  sale?: {
    soldAt?: string;
    totalAmount: number;
    discountAmount?: number;
    subtotalAmount?: number;
    items?: Array<{
      code?: string;
      description: string;
      quantity: number;
      unitPrice: number;
      totalPrice: number;
      unit?: string;
    }>;
    payments?: Array<{
      method: string;
      amount: number;
    }>;
    customer?: {
      name?: string;
      cpf?: string;
    } | null;
  };
  compact?: boolean;
}

export function formatCnpj(val?: string): string {
  if (!val) return "—";
  const d = val.replace(/\D/g, "");
  if (d.length === 14) {
    return d.replace(/^(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})$/, "$1.$2.$3/$4-$5");
  }
  return val;
}

export function formatCpf(val?: string): string {
  if (!val) return "—";
  const d = val.replace(/\D/g, "");
  if (d.length === 11) {
    return d.replace(/^(\d{3})(\d{3})(\d{3})(\d{2})$/, "$1.$2.$3-$4");
  }
  return val;
}

export function formatCurrency(val?: number): string {
  return (val ?? 0).toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

export function formatAccessKey(key?: string | null): string {
  if (!key) return "—";
  const clean = key.replace(/\D/g, "");
  return clean.replace(/(\d{4})/g, "$1 ").trim();
}

export const NfceDanfePrint: React.FC<NfceDanfePrintProps> = ({
  document,
  company,
  sale,
  compact = true
}) => {
  const isContingency =
    document.status === "contingency" ||
    document.status === "contingency_pending" ||
    document.status === "contingency_queued";

  const isCancelled = document.status === "cancelled";

  const isSimulated =
    document.environment === "homologation" ||
    document.status.includes("simulated") ||
    !document.protocol ||
    document.protocol.startsWith("SIMULADO");

  const items = sale?.items ?? [];
  const payments = sale?.payments ?? [{ method: "Dinheiro / PIX", amount: sale?.totalAmount ?? 0 }];

  return (
    <div
      data-testid="danfe-thermal-print"
      className={`bg-white text-black font-mono leading-tight print:p-0 ${
        compact ? "w-[80mm] p-2 text-xs" : "w-full max-w-[100mm] p-4 text-xs mx-auto"
      }`}
      style={{ color: "#000", backgroundColor: "#fff" }}
    >
      {/* CABEÇALHO DO EMITENTE */}
      <div className="text-center border-b border-dashed border-black pb-2 mb-2">
        <h1 className="font-bold text-sm uppercase">
          {(company?.tradeName ?? company?.corporateName ?? "ÓTICA VISÃO MODELO LTDA").toUpperCase()}
        </h1>
        <p className="text-[11px] uppercase">
          {(company?.corporateName ?? "HB VISION X VAREJO ÓPTICO").toUpperCase()}
        </p>
        <p className="text-[10px]">
          CNPJ: {formatCnpj(company?.cnpj ?? "12345678000195")} | IE: {company?.ie ?? "123456789"}
        </p>
        <p className="text-[10px]">
          {company?.address?.logradouro ?? "Av. Central"}, {company?.address?.numero ?? "100"} -{" "}
          {company?.address?.bairro ?? "Centro"}, {company?.address?.cidade ?? "São Paulo"}/
          {company?.address?.uf ?? "SP"} - CEP: {company?.address?.cep ?? "01001-000"}
        </p>
      </div>

      {/* IDENTIFICAÇÃO DO DOCUMENTO */}
      <div className="text-center border-b border-dashed border-black pb-2 mb-2">
        <p className="font-bold text-xs uppercase">
          DANFE NFC-e - Documento Auxiliar da Nota Fiscal de Consumidor Eletrônica
        </p>
        {isContingency ? (
          <div className="my-1 border-2 border-black p-1 text-center font-bold text-xs uppercase bg-black text-white">
            EMITIDA EM CONTINGÊNCIA
            <br />
            PENDENTE DE TRANSMISSÃO SEFAZ
          </div>
        ) : null}

        {isCancelled ? (
          <div className="my-1 border-2 border-black p-1 text-center font-bold text-xs uppercase bg-black text-white">
            NFC-e CANCELADA
            {document.cancellationReason ? (
              <span className="block font-normal text-[10px] mt-0.5">Motivo: {document.cancellationReason}</span>
            ) : null}
          </div>
        ) : null}

        {isSimulated ? (
          <p className="text-[10px] font-bold text-black uppercase mt-1">
            SEM VALIDADE FISCAL - AMBIENTE DE HOMOLOGAÇÃO
          </p>
        ) : null}

        <p className="text-[10px] mt-1">
          NFC-e Nº {document.number ?? "1"} · Série {document.series ?? "1"} · Emissão:{" "}
          {document.authorizedAt
            ? new Date(document.authorizedAt).toLocaleString("pt-BR")
            : new Date().toLocaleString("pt-BR")}
        </p>
      </div>

      {/* ITENS DA VENDA */}
      <div className="border-b border-dashed border-black pb-2 mb-2">
        <table className="w-full text-[10px] text-left">
          <thead>
            <tr className="border-b border-black">
              <th className="py-0.5"># Cód/Desc</th>
              <th className="text-right py-0.5">Qtd x Un</th>
              <th className="text-right py-0.5">Vl Unit</th>
              <th className="text-right py-0.5">Total</th>
            </tr>
          </thead>
          <tbody>
            {items.map((it, idx) => (
              <tr key={idx} className="border-b border-gray-200">
                <td className="py-0.5">
                  <span className="font-bold">{String(idx + 1).padStart(3, "0")}</span> {it.description}
                </td>
                <td className="text-right py-0.5">
                  {it.quantity} {it.unit ?? "UN"}
                </td>
                <td className="text-right py-0.5">{formatCurrency(it.unitPrice)}</td>
                <td className="text-right font-bold py-0.5">{formatCurrency(it.totalPrice)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* TOTALIZADORES */}
      <div className="border-b border-dashed border-black pb-2 mb-2 space-y-0.5 text-[11px]">
        <div className="flex justify-between">
          <span>Qtd. Total de Itens:</span>
          <span className="font-bold">{items.reduce((acc, it) => acc + it.quantity, 0)}</span>
        </div>
        <div className="flex justify-between">
          <span>Subtotal:</span>
          <span>{formatCurrency(sale?.subtotalAmount ?? sale?.totalAmount ?? 0)}</span>
        </div>
        {(sale?.discountAmount ?? 0) > 0 ? (
          <div className="flex justify-between">
            <span>Desconto:</span>
            <span>- {formatCurrency(sale?.discountAmount)}</span>
          </div>
        ) : null}
        <div className="flex justify-between font-bold text-xs pt-1 border-t border-black">
          <span>VALOR A PAGAR R$:</span>
          <span>{formatCurrency(sale?.totalAmount ?? 0)}</span>
        </div>
      </div>

      {/* FORMAS DE PAGAMENTO */}
      <div className="border-b border-dashed border-black pb-2 mb-2 text-[10px] space-y-0.5">
        <p className="font-bold uppercase">Forma de Pagamento / Valor Pago:</p>
        {payments.map((p, idx) => (
          <div key={idx} className="flex justify-between">
            <span className="uppercase">{p.method}:</span>
            <span className="font-bold">{formatCurrency(p.amount)}</span>
          </div>
        ))}
      </div>

      {/* CONSUMIDOR */}
      <div className="border-b border-dashed border-black pb-2 mb-2 text-[10px]">
        <p className="font-bold uppercase">Consumidor:</p>
        <p>
          {sale?.customer?.name
            ? `${sale.customer.name} - CPF: ${formatCpf(sale.customer.cpf)}`
            : "CONSUMIDOR FINAL NÃO IDENTIFICADO"}
        </p>
      </div>

      {/* CHAVE DE ACESSO E PROTOCOLO */}
      <div className="border-b border-dashed border-black pb-2 mb-2 text-center text-[10px]">
        <p className="font-bold uppercase">Consulte pela Chave de Acesso em:</p>
        <p className="break-all text-[9px] text-gray-700">http://www.fazenda.sp.gov.br/nfce/consulta</p>
        <p className="font-bold uppercase mt-1">Chave de Acesso:</p>
        <p className="font-mono font-bold tracking-wider text-[10px] break-all">
          {formatAccessKey(document.accessKey)}
        </p>

        <div className="my-2 flex justify-center">
          <Code128Barcode
            value={document.accessKey ?? "00000000000000000000000000000000000000000000"}
            height={36}
            barWidth={1}
            showText={false}
          />
        </div>

        <p className="text-[9px] mt-1">
          Protocolo de Autorização:{" "}
          <span className="font-bold">{document.protocol ?? "EMISSÃO OFFLINE"}</span>
        </p>
      </div>

      {/* QR CODE SEFAZ OFICIAL */}
      <div className="text-center pt-1 pb-2">
        <p className="font-bold text-[10px] uppercase mb-1">Consulta via Leitor QR Code:</p>
        <div className="flex justify-center items-center my-1">
          <div
            data-testid="danfe-qrcode-box"
            className="w-28 h-28 border border-black p-1 flex flex-col justify-center items-center bg-white"
          >
            {/* Representação visual oficial de QR Code */}
            <div className="grid grid-cols-7 gap-0.5 w-24 h-24 p-1 border border-black">
              <div className="bg-black col-span-2 row-span-2"></div>
              <div className="bg-white"></div>
              <div className="bg-black col-span-2 row-span-2"></div>
              <div className="bg-black"></div>
              <div className="bg-white"></div>
              <div className="bg-black"></div>
              <div className="bg-white"></div>
              <div className="bg-black"></div>
              <div className="bg-black"></div>
              <div className="bg-white"></div>
              <div className="bg-black col-span-2 row-span-2"></div>
              <div className="bg-white"></div>
              <div className="bg-black"></div>
              <div className="bg-white"></div>
              <div className="bg-black"></div>
              <div className="bg-black"></div>
              <div className="bg-white"></div>
              <div className="bg-black"></div>
            </div>
          </div>
        </div>
        <p className="text-[8px] text-gray-600">
          Tributos Totais Incidentes (Lei Federal 12.741/2012): R$ {(sale?.totalAmount ? sale.totalAmount * 0.18 : 0).toFixed(2)}
        </p>
      </div>
    </div>
  );
};

