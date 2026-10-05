"use client";

import React, { useMemo } from "react";
import { formatBrlCurrency, formatOrigemMercadoria } from "@/lib/utils/productFinancials";
import { ArrowRight, ChevronDown, ChevronRight, Lock } from "lucide-react";

/**
 * Domain dictionary for product audit event action codes.
 */
export const PRODUCT_AUDIT_ACTION_MAP: Record<string, { label: string; section: string }> = {
  "product.created": {
    label: "Produto cadastrado",
    section: "Geral"
  },
  "product.updated": {
    label: "Produto atualizado",
    section: "Geral"
  },
  "product.general.updated": {
    label: "Identificação e catálogo atualizados",
    section: "Geral"
  },
  "product.optical.updated": {
    label: "Especificação óptica atualizada",
    section: "Óptico"
  },
  "product.commercial.updated": {
    label: "Preço e dados comerciais atualizados",
    section: "Comercial"
  },
  "product.fiscal.updated": {
    label: "Classificação fiscal atualizada",
    section: "Fiscal"
  },
  "product.barcode.added": {
    label: "Código de barras vinculado",
    section: "Códigos de Barras"
  },
  "product.barcode.deleted": {
    label: "Código de barras removido",
    section: "Códigos de Barras"
  },
  "product.supplier.added": {
    label: "Fornecedor homologado vinculado",
    section: "Fornecedores"
  },
  "product.supplier.deleted": {
    label: "Fornecedor desvinculado",
    section: "Fornecedores"
  },
  "stock.adjustment.created": {
    label: "Ajuste de estoque registrado",
    section: "Estoque"
  },
  "ATTACHMENT_ADD": {
    label: "Arquivo anexado",
    section: "Mídia"
  },
  "ATTACHMENT_DELETE": {
    label: "Arquivo desvinculado",
    section: "Mídia"
  }
};

/**
 * Strictly allowed product property definitions with semantic formatters.
 * Unmapped/sensitive properties are strictly blocked from inline rendering.
 */
export interface AllowedFieldDefinition {
  label: string;
  format: (value: any) => string;
}

export const PRODUCT_ALLOWED_FIELDS: Record<string, AllowedFieldDefinition> = {
  // Identification & General
  name: {
    label: "Nome do Produto",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },
  sku: {
    label: "SKU / Código Interno",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },
  description: {
    label: "Descrição",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },
  status: {
    label: "Status",
    format: (v) => (v === "active" ? "Ativo" : v === "inactive" ? "Inativo" : v === "blocked" ? "Bloqueado" : String(v ?? "Não informado"))
  },
  stockControl: {
    label: "Controla Estoque",
    format: (v) => (v === true ? "Sim" : v === false ? "Não" : "Não informado")
  },
  productType: {
    label: "Tipo de Item",
    format: (v) => {
      if (!v) return "Não informado";
      const map: Record<string, string> = {
        frame: "Armação",
        lens: "Lente Oftálmica",
        contact_lens: "Lente de Contato",
        sunglass: "Solar",
        accessory: "Acessório",
        service: "Serviço",
        product: "Produto Geral"
      };
      return map[String(v).toLowerCase()] ?? String(v);
    }
  },

  // Commercial
  price: {
    label: "Preço de Venda",
    format: (v) => formatBrlCurrency(v)
  },
  cost: {
    label: "Preço de Custo",
    format: (v) => (v != null ? formatBrlCurrency(v) : "Não informado")
  },
  lastCost: {
    label: "Último Custo Homologado",
    format: (v) => (v != null ? formatBrlCurrency(v) : "Não informado")
  },

  // Fiscal
  ncm: {
    label: "NCM",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },
  cest: {
    label: "CEST",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },
  originCode: {
    label: "Origem da Mercadoria",
    format: (v) => formatOrigemMercadoria(v)
  },
  taxUnit: {
    label: "Unidade Tributável",
    format: (v) => (v != null && v !== "" ? String(v) : "UN")
  },
  cfopSaidaInterna: {
    label: "CFOP Padrão",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },

  // Optical Specifications (Frame)
  eyeSize: {
    label: "Aro (Horizontal A)",
    format: (v) => (v != null ? `${v} mm` : "Não informado")
  },
  bridge: {
    label: "Ponte (DBL)",
    format: (v) => (v != null ? `${v} mm` : "Não informado")
  },
  temple: {
    label: "Haste",
    format: (v) => (v != null ? `${v} mm` : "Não informado")
  },
  measureB: {
    label: "Altura Vertical (B)",
    format: (v) => (v != null ? `${v} mm` : "Não informado")
  },
  ed: {
    label: "Maior Diâmetro (ED)",
    format: (v) => (v != null ? `${v} mm` : "Não informado")
  },
  material: {
    label: "Material",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },
  color: {
    label: "Cor",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },
  shape: {
    label: "Formato",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },

  // Barcodes & Suppliers
  barcode: {
    label: "Código de Barras (GTIN)",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },
  supplierId: {
    label: "ID do Fornecedor",
    format: (v) => (v != null && v !== "" ? String(v) : "Não informado")
  },
  isPreferred: {
    label: "Fornecedor Preferencial",
    format: (v) => (v === true ? "Sim" : v === false ? "Não" : "Não informado")
  },
  version: {
    label: "Versão (OCC)",
    format: (v) => (v != null ? `v${v}` : "—")
  }
};

/**
 * Denylist of sensitive terms that must never be rendered in diffs.
 */
const SENSITIVE_KEYS = new Set([
  "password",
  "passwordhash",
  "token",
  "secret",
  "authorization",
  "bearer",
  "credentials",
  "salt",
  "apikey",
  "connectionstring"
]);

function parseJsonSafe(raw: unknown): Record<string, any> | null {
  if (!raw) return null;
  if (typeof raw === "object") return raw as Record<string, any>;
  if (typeof raw === "string") {
    try {
      const parsed = JSON.parse(raw);
      if (typeof parsed === "object" && parsed !== null) return parsed;
    } catch {
      return null;
    }
  }
  return null;
}

export interface AuditDiffViewerProps {
  before?: unknown;
  after?: unknown;
  metadata?: unknown;
  canViewCost?: boolean;
}

export function AuditDiffViewer({
  before,
  after,
  metadata,
  canViewCost = true
}: AuditDiffViewerProps) {
  const [showTechnicalDetails, setShowTechnicalDetails] = React.useState(false);

  const beforeObj = useMemo(() => parseJsonSafe(before), [before]);
  const afterObj = useMemo(() => parseJsonSafe(after), [after]);
  const metaObj = useMemo(() => parseJsonSafe(metadata), [metadata]);

  // Compute unified keys between before and after
  const allKeys = useMemo(() => {
    const keys = new Set<string>();
    if (beforeObj) Object.keys(beforeObj).forEach((k) => keys.add(k));
    if (afterObj) Object.keys(afterObj).forEach((k) => keys.add(k));
    return Array.from(keys);
  }, [beforeObj, afterObj]);

  // Filter allowed safe keys vs unmapped keys
  const { allowedDiffs, unmappedDiffs } = useMemo(() => {
    const allowed: Array<{
      key: string;
      label: string;
      beforeFormatted: string;
      afterFormatted: string;
      hasChanged: boolean;
    }> = [];

    const unmapped: Array<{ key: string; beforeRaw: any; afterRaw: any }> = [];

    allKeys.forEach((rawKey) => {
      const lowerKey = rawKey.toLowerCase();
      // Enforce strict security denylist
      if (SENSITIVE_KEYS.has(lowerKey)) return;

      // Check for price/cost RBAC
      if (!canViewCost && (lowerKey.includes("cost") || lowerKey === "lastcost")) {
        allowed.push({
          key: rawKey,
          label: "Preço de Custo",
          beforeFormatted: "Sem permissão",
          afterFormatted: "Sem permissão",
          hasChanged: false
        });
        return;
      }

      const def = PRODUCT_ALLOWED_FIELDS[rawKey];
      const beforeVal = beforeObj ? beforeObj[rawKey] : undefined;
      const afterVal = afterObj ? afterObj[rawKey] : undefined;

      if (def) {
        const beforeFormatted = beforeVal !== undefined ? def.format(beforeVal) : "Não informado";
        const afterFormatted = afterVal !== undefined ? def.format(afterVal) : "Não informado";
        const hasChanged = JSON.stringify(beforeVal) !== JSON.stringify(afterVal);

        allowed.push({
          key: rawKey,
          label: def.label,
          beforeFormatted,
          afterFormatted,
          hasChanged
        });
      } else {
        unmapped.push({
          key: rawKey,
          beforeRaw: beforeVal,
          afterRaw: afterVal
        });
      }
    });

    return { allowedDiffs: allowed, unmappedDiffs: unmapped };
  }, [allKeys, beforeObj, afterObj, canViewCost]);

  if (allowedDiffs.length === 0 && unmappedDiffs.length === 0 && !metaObj) {
    return (
      <div className="text-[11px] text-muted-foreground italic">
        Sem dados de alteração detalhados.
      </div>
    );
  }

  return (
    <div className="space-y-2 mt-1.5">
      {/* Semantic Allowed Diffs Table */}
      {allowedDiffs.length > 0 ? (
        <div className="rounded-lg border border-border/60 bg-background/50 divide-y divide-border/40 overflow-hidden text-xs">
          {allowedDiffs.map((diff) => (
            <div
              key={diff.key}
              className="grid grid-cols-1 sm:grid-cols-12 items-center gap-1.5 px-3 py-1.5 hover:bg-muted/15 transition-colors"
            >
              <div className="sm:col-span-4 font-medium text-foreground truncate">
                {diff.label}
              </div>
              <div className="sm:col-span-8 flex items-center gap-2 font-mono text-[11px]">
                <span
                  className={
                    diff.hasChanged
                      ? "text-muted-foreground line-through opacity-80"
                      : "text-muted-foreground"
                  }
                >
                  {diff.beforeFormatted}
                </span>
                <ArrowRight className="h-3 w-3 shrink-0 text-muted-foreground/60" />
                <span
                  className={
                    diff.hasChanged
                      ? "font-semibold text-emerald-600 dark:text-emerald-400"
                      : "text-foreground"
                  }
                >
                  {diff.afterFormatted}
                </span>
              </div>
            </div>
          ))}
        </div>
      ) : null}

      {/* Unmapped Technical Metadata Collapsible */}
      {(unmappedDiffs.length > 0 || metaObj) ? (
        <div className="pt-1">
          <button
            type="button"
            onClick={() => setShowTechnicalDetails(!showTechnicalDetails)}
            className="inline-flex items-center gap-1 text-[11px] font-medium text-muted-foreground hover:text-foreground transition-colors"
          >
            {showTechnicalDetails ? (
              <ChevronDown className="h-3 w-3" />
            ) : (
              <ChevronRight className="h-3 w-3" />
            )}
            <span>Ver detalhes técnicos adicionais ({unmappedDiffs.length + (metaObj ? 1 : 0)})</span>
          </button>

          {showTechnicalDetails ? (
            <div className="mt-1.5 rounded-lg border border-border/60 bg-muted/20 p-2.5 space-y-2 text-[11px]">
              {unmappedDiffs.map((u) => (
                <div key={u.key} className="flex flex-wrap items-center gap-2">
                  <span className="font-mono font-medium text-foreground">{u.key}:</span>
                  <span className="text-muted-foreground line-through">
                    {u.beforeRaw != null ? String(u.beforeRaw) : "null"}
                  </span>
                  <span>→</span>
                  <span className="font-medium text-foreground">
                    {u.afterRaw != null ? String(u.afterRaw) : "null"}
                  </span>
                </div>
              ))}
              {metaObj ? (
                <div className="pt-1 border-t border-border/40 text-muted-foreground font-mono text-[10px]">
                  <strong>Metadados:</strong> {JSON.stringify(metaObj)}
                </div>
              ) : null}
            </div>
          ) : null}
        </div>
      ) : null}
    </div>
  );
}
