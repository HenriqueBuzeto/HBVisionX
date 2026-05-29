import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Button } from "@/components/ui/button";
import {
  DataTable,
  type DataTableColumn
} from "@/components/data-display/DataTable";

type ClientRow = {
  id: string;
  name: string;
  document: string;
  phone: string;
};

const mockClients: ClientRow[] = [];

const columns: DataTableColumn<ClientRow>[] = [
  { key: "name", header: "Nome" },
  { key: "document", header: "Documento" },
  { key: "phone", header: "Telefone" }
];

export default function ClientsPage() {
  return (
    <div className="space-y-6">
      <Breadcrumbs
        items={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Clientes" }
        ]}
      />

      <PageTitle
        title="Clientes"
        description="Gerencie os clientes da ótica, receitas e históricos."  
        actions={
          <Button>Novo cliente</Button>
        }
      />

      <section className="mb-4 rounded-lg border bg-background px-4 py-3">
        <p className="text-sm font-medium">Filtros</p>
        <div className="mt-3 grid gap-3 md:grid-cols-3">
          <input
            placeholder="Buscar por nome ou documento"
            className="h-9 rounded-md border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          />
          <input
            placeholder="Telefone"
            className="h-9 rounded-md border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          />
        </div>
      </section>

      <DataTable<ClientRow>
        columns={columns}
        data={mockClients}
        isLoading={false}
        emptyMessage="Nenhum cliente cadastrado ainda."
      />
    </div>
  );
}

