import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import {
  DataTable,
  type DataTableColumn
} from "@/components/data-display/DataTable";
import { StatusBadge } from "@/components/status/StatusBadge";

type ServiceOrderRow = {
  id: string;
  number: string;
  clientName: string;
  status: "aberta" | "em-laboratorio" | "concluida" | "cancelada";
};

const mockServiceOrders: ServiceOrderRow[] = [];

const columns: DataTableColumn<ServiceOrderRow>[] = [
  { key: "number", header: "Nº OS" },
  { key: "clientName", header: "Cliente" },
  {
    key: "status",
    header: "Status",
    render: (row) => {
      const map: Record<ServiceOrderRow["status"], { label: string; variant: any }> = {
        aberta: { label: "Aberta", variant: "warning" },
        "em-laboratorio": { label: "Em laboratório", variant: "warning" },
        concluida: { label: "Concluída", variant: "success" },
        cancelada: { label: "Cancelada", variant: "error" }
      };
      const info = map[row.status];
      return <StatusBadge label={info.label} variant={info.variant} />;
    }
  }
];

export default function ServiceOrdersPage() {
  return (
    <div className="space-y-6">
      <Breadcrumbs
        items={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Ordens de Serviço" }
        ]}
      />

      <PageTitle
        title="Ordens de Serviço"
        description="Acompanhe o ciclo completo das ordens, do pedido ao laboratório."
      />

      <section className="filter-card-premium space-y-4">
        <div className="flex items-center gap-2 font-semibold text-foreground text-sm">
          <span className="text-orange-500 font-bold">OS</span>
          Filtros de Pesquisa
        </div>
        <div className="grid gap-3 md:grid-cols-4">
          <input
            placeholder="Nº OS"
            className="input-premium"
          />
          <input
            placeholder="Cliente"
            className="input-premium"
          />
        </div>
      </section>

      <DataTable<ServiceOrderRow>
        columns={columns}
        data={mockServiceOrders}
        isLoading={false}
        emptyMessage="Nenhuma ordem de serviço cadastrada."
      />
    </div>
  );
}

