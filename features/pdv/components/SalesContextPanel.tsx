"use client";

import { Button } from "@/components/ui/button";
import { usePdvSale } from "@/features/pdv/sale/PdvSaleContext";
import { ChevronDown } from "lucide-react";

export function SalesContextPanel() {
  const { state, setState } = usePdvSale();

  return (
    <section className="rounded-xl border border-border/60 bg-white p-4 shadow-sm md:p-5">
      <header className="mb-3 flex items-center justify-between gap-3">
        <div>
          <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
            Contexto da venda
          </p>
          <h2 className="text-sm font-semibold text-foreground">
            Cliente, empresa e regras de preço/pagamento
          </h2>
        </div>
        <Button variant="outline" size="sm" className="h-8 text-xs">
          Trocar cliente (F2)
        </Button>
      </header>

      <div className="grid grid-cols-1 gap-3 md:grid-cols-2 lg:grid-cols-4">
        <Block
          label="Cliente selecionado"
          value={`${state.customer.id} · ${state.customer.name}`}
          onEditHint="Clique para editar"
        />

        <Block
          label="Empresa / Filial"
          value={`${state.company.name} · ${state.branch.name}`}
          onEditHint="Alterar"
        />

        <EditableSelect
          label="Tipo de venda"
          valueLabel={saleTypeLabel(state.saleType)}
          onChange={(value) =>
            setState((prev) => ({ ...prev, saleType: value }))
          }
          options={[
            { value: "cash", label: "À vista" },
            { value: "credit", label: "Crédito" },
            { value: "debit", label: "Débito" },
            { value: "pix", label: "PIX" },
            { value: "agreement", label: "Convênio" }
          ]}
        />

        <EditableInput
          label="Condição de pagamento"
          value={`${state.paymentCondition.id} · ${state.paymentCondition.label}`}
          onChange={(raw) =>
            setState((prev) => ({
              ...prev,
              paymentCondition: { ...prev.paymentCondition, label: raw }
            }))
          }
          placeholder="Ex.: 2002 · Dinheiro - à vista"
        />

        <EditableInput
          label="Tabela de preço"
          value={`${state.priceTable.id} · ${state.priceTable.label}`}
          onChange={(raw) =>
            setState((prev) => ({
              ...prev,
              priceTable: { ...prev.priceTable, label: raw }
            }))
          }
          placeholder="Ex.: AVISTA · Tabela à vista"
        />

        <EditableInput
          label="Convênio (opcional)"
          value={state.optional.agreement?.label ?? ""}
          onChange={(raw) =>
            setState((prev) => ({
              ...prev,
              optional: {
                ...prev.optional,
                agreement: raw ? { id: "0", label: raw } : undefined
              }
            }))
          }
          placeholder="Selecionar convênio"
        />

        <EditableInput
          label="Receita (opcional)"
          value={state.optional.prescription?.label ?? ""}
          onChange={(raw) =>
            setState((prev) => ({
              ...prev,
              optional: {
                ...prev.optional,
                prescription: raw ? { id: "0", label: raw } : undefined
              }
            }))
          }
          placeholder="Vincular receita"
        />

        <Block
          label="Status do caixa"
          value={state.cashRegisterStatus === "open" ? "Aberto" : "Fechado"}
          tone={state.cashRegisterStatus === "open" ? "success" : "danger"}
        />
      </div>
    </section>
  );
}

function Block({
  label,
  value,
  onEditHint,
  tone = "neutral"
}: {
  label: string;
  value: string;
  onEditHint?: string;
  tone?: "neutral" | "success" | "danger";
}) {
  const toneClass =
    tone === "success"
      ? "bg-emerald-50 text-emerald-800 border-emerald-100"
      : tone === "danger"
        ? "bg-rose-50 text-rose-800 border-rose-100"
        : "bg-background text-foreground border-border";

  return (
    <div className="rounded-xl border px-3 py-2">
      <div className="flex items-center justify-between gap-2">
        <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
          {label}
        </span>
        {onEditHint ? (
          <span className="text-[11px] text-muted-foreground">{onEditHint}</span>
        ) : null}
      </div>
      <div className={`mt-1 rounded-lg border px-2 py-1.5 text-sm font-medium ${toneClass}`}>
        <span className="truncate">{value}</span>
      </div>
    </div>
  );
}

function EditableInput({
  label,
  value,
  placeholder,
  onChange
}: {
  label: string;
  value: string;
  placeholder: string;
  onChange: (value: string) => void;
}) {
  return (
    <label className="rounded-xl border border-border bg-background px-3 py-2">
      <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
        {label}
      </span>
      <input
        value={value}
        onChange={(e) => onChange(e.target.value)}
        placeholder={placeholder}
        className="mt-1 h-9 w-full rounded-lg border border-border bg-white px-2 text-sm text-foreground shadow-sm placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
      />
    </label>
  );
}

function EditableSelect({
  label,
  valueLabel,
  options,
  onChange
}: {
  label: string;
  valueLabel: string;
  options: Array<{ value: any; label: string }>;
  onChange: (value: any) => void;
}) {
  return (
    <div className="rounded-xl border border-border bg-background px-3 py-2">
      <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
        {label}
      </span>
      <div className="mt-1 relative">
        <select
          className="h-9 w-full appearance-none rounded-lg border border-border bg-white px-2 pr-9 text-sm text-foreground shadow-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
          value={options.find((o) => o.label === valueLabel)?.value ?? options[0]?.value}
          onChange={(e) => onChange(e.target.value)}
        >
          {options.map((opt) => (
            <option key={String(opt.value)} value={opt.value}>
              {opt.label}
            </option>
          ))}
        </select>
        <ChevronDown className="pointer-events-none absolute right-2 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
      </div>
    </div>
  );
}

function saleTypeLabel(value: string) {
  switch (value) {
    case "cash":
      return "À vista";
    case "credit":
      return "Crédito";
    case "debit":
      return "Débito";
    case "pix":
      return "PIX";
    case "agreement":
      return "Convênio";
    default:
      return "À vista";
  }
}

