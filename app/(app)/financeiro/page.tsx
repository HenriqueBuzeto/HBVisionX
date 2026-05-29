import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";

export default function FinancePage() {
  return (
    <div className="space-y-6">
      <Breadcrumbs
        items={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro" }
        ]}
      />

      <PageTitle
        title="Financeiro"
        description="Resumo financeiro com visão de contas, caixa e recebíveis."
      />

      <section className="grid gap-4 md:grid-cols-3">
        <div className="rounded-lg border bg-background px-4 py-3">
          <p className="text-xs text-muted-foreground">
            Contas a receber (30 dias)
          </p>
          <p className="mt-1 text-2xl font-semibold">R$ 0,00</p>
        </div>
        <div className="rounded-lg border bg-background px-4 py-3">
          <p className="text-xs text-muted-foreground">
            Contas a pagar (30 dias)
          </p>
          <p className="mt-1 text-2xl font-semibold">R$ 0,00</p>
        </div>
        <div className="rounded-lg border bg-background px-4 py-3">
          <p className="text-xs text-muted-foreground">
            Saldo previsto
          </p>
          <p className="mt-1 text-2xl font-semibold">R$ 0,00</p>
        </div>
      </section>
    </div>
  );
}

