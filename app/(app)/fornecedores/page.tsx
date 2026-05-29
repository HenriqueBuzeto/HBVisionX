import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { PageTitle } from "@/components/layout/PageTitle";
import { EmptyState } from "@/components/feedback/EmptyState";

export default function FornecedoresPage() {
  return (
    <div className="space-y-6">
      <Breadcrumbs
        items={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Cadastro" },
          { label: "Fornecedores" }
        ]}
      />
      <PageTitle
        title="Fornecedores"
        description="Cadastro e gestão de fornecedores."
      />
      <EmptyState
        title="Em construção"
        description="Esta página é um placeholder para o módulo de fornecedores."
      />
    </div>
  );
}

