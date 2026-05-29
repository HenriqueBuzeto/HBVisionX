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

      <section className="mb-4 rounded-lg border bg-background px-4 py-3">
        <p className="text-sm font-medium">Filtros</p>
        <div className="mt-3 grid gap-3 md:grid-cols-4">
          <input
            placeholder="Nº OS"
            className="h-9 rounded-md border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          />
          <input
            placeholder="Cliente"
            className="h-9 rounded-md border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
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

