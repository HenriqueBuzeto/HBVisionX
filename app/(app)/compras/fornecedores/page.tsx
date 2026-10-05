"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { PurchasePageLayout, PurchaseFilters, PurchaseDataTable, PurchaseColumnDef } from "@/features/purchases/shared/components/PurchaseCore";
import { PurchasePageHeader } from "@/features/purchases/shared/components/PurchasePageHeader";
import { PurchaseKpiGrid, PurchaseKpi } from "@/features/purchases/shared/components/PurchaseKpiGrid";
import { PurchaseStatusBadge } from "@/features/purchases/shared/components/PurchaseStatusBadge";
import { FinancialDrawer } from "@/components/financial/FinancialDrawer";

// Primitives
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";

// Icons
import { Plus, RefreshCcw, Star, Phone, Mail, MapPin, Landmark } from "lucide-react";
import { cn } from "@/lib/utils";
import { FinancialFilterState } from "@/components/financial/types";

type Supplier = {
  id: string;
  name: string;
  document: string;
  stateRegistration?: string;
  paymentTermDays: number;
  rating: number; // 0-5
  contactEmail: string;
  contactPhone: string;
  address: string;
  status: "active" | "inactive";
};

export default function ComprasFornecedoresPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [suppliers, setSuppliers] = useState<Supplier[]>([
    {
      id: "1",
      name: "Luxottica Brasil Ltda",
      document: "01.234.567/0001-89",
      stateRegistration: "110.220.330.440",
      paymentTermDays: 30,
      rating: 4.7,
      contactEmail: "vendas@luxottica.com.br",
      contactPhone: "(11) 4004-9876",
      address: "Av. Paulista, 1000 - São Paulo/SP",
      status: "active"
    },
    {
      id: "2",
      name: "Sáfilo do Brasil",
      document: "98.765.432/0001-10",
      stateRegistration: "550.660.770.880",
      paymentTermDays: 45,
      rating: 4.2,
      contactEmail: "comercial@safilo.com",
      contactPhone: "(11) 3003-1234",
      address: "Rua Bela Cintra, 500 - São Paulo/SP",
      status: "active"
    }
  ]);

  const [selectedSupplier, setSelectedSupplier] = useState<Supplier | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);
  const [openCreate, setOpenCreate] = useState(false);

  // Form States
  const [newName, setNewName] = useState("");
  const [newDoc, setNewDoc] = useState("");
  const [newIE, setNewIE] = useState("");
  const [newDays, setNewDays] = useState("30");
  const [newEmail, setNewEmail] = useState("");
  const [newPhone, setNewPhone] = useState("");
  const [newAddress, setNewAddress] = useState("");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  useEffect(() => {
    loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filterState]);

  const handleCreate = () => {
    if (!newName || !newDoc || !newEmail) {
      toast.error("Por favor, preencha nome, CNPJ/CPF e e-mail.");
      return;
    }

    const nextSup: Supplier = {
      id: Math.random().toString(),
      name: newName,
      document: newDoc,
      stateRegistration: newIE,
      paymentTermDays: parseInt(newDays) || 30,
      rating: 5.0, // New supplier default rating
      contactEmail: newEmail,
      contactPhone: newPhone,
      address: newAddress,
      status: "active"
    };

    setSuppliers(prev => [...prev, nextSup]);
    toast.success("Fornecedor cadastrado!");
    setOpenCreate(false);

    // Reset
    setNewName("");
    setNewDoc("");
    setNewIE("");
    setNewDays("30");
    setNewEmail("");
    setNewPhone("");
    setNewAddress("");
  };

  const filteredSuppliers = useMemo(() => {
    const q = (filterState.searchQuery || "").trim().toLowerCase();
    return suppliers.filter(s => {
      if (q) {
        return s.name.toLowerCase().includes(q) || s.document.includes(q);
      }
      return true;
    });
  }, [suppliers, filterState.searchQuery]);

  const kpis: PurchaseKpi[] = useMemo(() => {
    return [
      {
        id: "total_fornecedores",
        title: "Fornecedores Ativos",
        value: suppliers.filter(s => s.status === "active").length,
        format: "number",
        iconName: "users"
      },
      {
        id: "prazo_medio_term",
        title: "Prazo Médio Comercial",
        value: suppliers.reduce((acc, s) => acc + s.paymentTermDays, 0) / suppliers.length || 0,
        format: "number",
        iconName: "trend",
        changeLabel: "Dias médios para pagamento"
      }
    ];
  }, [suppliers]);

  // Columns definition
  const columns: PurchaseColumnDef<any>[] = [
    {
      id: "nome",
      header: "Fornecedor",
      cell: (row) => (
        <div className="space-y-0.5">
          <div className="font-bold text-foreground">{row.name}</div>
          <div className="text-[10px] text-muted-foreground font-mono">{row.document}</div>
        </div>
      ),
      enableSorting: true,
      sortingKey: "name"
    },
    {
      id: "prazo",
      header: "Prazo Comercial",
      cell: (row) => <span>{row.paymentTermDays} dias</span>,
      enableSorting: true,
      sortingKey: "paymentTermDays"
    },
    {
      id: "rating",
      header: "Rating",
      cell: (row) => (
        <div className="flex items-center gap-1">
          <Star className="h-3.5 w-3.5 fill-amber-400 text-amber-400" />
          <span className="font-bold">{row.rating.toFixed(1)}</span>
        </div>
      ),
      enableSorting: true,
      sortingKey: "rating"
    },
    {
      id: "email",
      header: "E-mail de Contato",
      cell: (row) => <span className="text-muted-foreground">{row.contactEmail}</span>
    },
    {
      id: "telefone",
      header: "Telefone",
      cell: (row) => <span>{row.contactPhone}</span>
    }
  ];

  return (
    <PurchasePageLayout isLoading={loading}>
      <PurchasePageHeader
        title="Fornecedores"
        description="Gestão de fornecedores parceiros, termos comerciais e histórico de entregas."
        breadcrumbs={[
          { label: "Compras" },
          { label: "Fornecedores" }
        ]}
        actions={
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={loadData} className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center">
              <RefreshCcw className="h-4 w-4" />
            </Button>
            <Button size="sm" onClick={() => setOpenCreate(true)} className="h-9 rounded-full bg-orange-600 hover:bg-orange-700 text-white">
              <Plus className="mr-2 h-4 w-4" /> Novo Fornecedor
            </Button>
          </div>
        }
      />

      <div className="space-y-6">
        <PurchaseFilters 
          onChange={setFilterState}
          options={{
            statuses: [
              { name: "Ativo", id: "active" },
              { name: "Inativo", id: "inactive" }
            ]
          }}
        />

        <PurchaseKpiGrid kpis={kpis} loading={loading} />

        <div className="mt-6">
          <PurchaseDataTable 
            data={filteredSuppliers}
            columns={columns}
            loading={loading}
            onRowClick={(row) => {
              setSelectedSupplier(row);
              setIsDrawerOpen(true);
            }}
          />
        </div>
      </div>

      {/* Detail Drawer */}
      {selectedSupplier && (
        <FinancialDrawer
          open={isDrawerOpen}
          onOpenChange={setIsDrawerOpen}
          title={selectedSupplier.name}
          description="Detalhamento comercial, ratings, prazos e auditorias."
          tabs={[
            {
              value: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-3 bg-muted/20 dark:bg-white/[0.01] p-4 rounded-xl border border-border/40">
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Razão Social</span>
                      <span className="font-bold">{selectedSupplier.name}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">CNPJ</span>
                      <span className="font-bold font-mono">{selectedSupplier.document}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">IE</span>
                      <span className="font-bold font-mono">{selectedSupplier.stateRegistration || "Isento"}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Prazo Comercial</span>
                      <span className="font-bold flex items-center gap-1">
                        <Landmark className="h-3.5 w-3.5 text-primary" />
                        {selectedSupplier.paymentTermDays} dias
                      </span>
                    </div>
                  </div>

                  <div className="space-y-2 bg-muted/15 p-4 rounded-xl border border-border/40">
                    <h4 className="font-bold text-[10px] uppercase text-muted-foreground tracking-wider">Contatos e Endereço</h4>
                    <div className="space-y-1.5 leading-relaxed">
                      <div className="flex items-center gap-1.5">
                        <Mail className="h-3.5 w-3.5 text-muted-foreground" />
                        <span>{selectedSupplier.contactEmail}</span>
                      </div>
                      <div className="flex items-center gap-1.5">
                        <Phone className="h-3.5 w-3.5 text-muted-foreground" />
                        <span>{selectedSupplier.contactPhone}</span>
                      </div>
                      <div className="flex items-center gap-1.5">
                        <MapPin className="h-3.5 w-3.5 text-muted-foreground" />
                        <span>{selectedSupplier.address}</span>
                      </div>
                    </div>
                  </div>
                </div>
              )
            },
            {
              value: "historico",
              label: "Histórico",
              content: (
                <div className="space-y-3 text-xs leading-relaxed">
                  <div className="p-4 rounded-xl border border-border bg-card shadow-sm space-y-2">
                    <span className="font-bold text-foreground">Avaliação de Performance</span>
                    <div className="grid grid-cols-2 gap-2 text-[10px] mt-1 pt-1.5 border-t border-border/40">
                      <div>Preço: 4.8/5.0</div>
                      <div>Prazo: 4.5/5.0</div>
                      <div>Divergências: 4.8/5.0</div>
                      <div>Qualidade: 5.0/5.0</div>
                    </div>
                  </div>
                </div>
              )
            }
          ]}
        />
      )}

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-lg rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Novo Fornecedor</DialogTitle>
              <DialogDescription className="text-xs">Cadastre um fornecedor parceiro com informações cadastrais e comerciais completas.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label className="text-muted-foreground block mb-1">Razão Social / Nome</label>
                <Input className="h-9 rounded-xl text-xs" value={newName} onChange={(e) => setNewName(e.target.value)} placeholder="Ex.: Luxottica Brasil..." />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">CNPJ / CPF</label>
                <Input className="h-9 rounded-xl text-xs" value={newDoc} onChange={(e) => setNewDoc(e.target.value)} placeholder="00.000.000/0001-00" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Inscrição Estadual</label>
                <Input className="h-9 rounded-xl text-xs" value={newIE} onChange={(e) => setNewIE(e.target.value)} placeholder="000.000.000.000" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Prazo Comercial Médio (Dias)</label>
                <Input className="h-9 rounded-xl text-xs" value={newDays} onChange={(e) => setNewDays(e.target.value)} placeholder="30" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">E-mail</label>
                <Input className="h-9 rounded-xl text-xs" value={newEmail} onChange={(e) => setNewEmail(e.target.value)} placeholder="email@fornecedor.com" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Telefone</label>
                <Input className="h-9 rounded-xl text-xs" value={newPhone} onChange={(e) => setNewPhone(e.target.value)} placeholder="(11) 99999-9999" />
              </div>
              <div className="sm:col-span-2">
                <label className="text-muted-foreground block mb-1">Endereço Comercial</label>
                <Input className="h-9 rounded-xl text-xs" value={newAddress} onChange={(e) => setNewAddress(e.target.value)} placeholder="Rua, número, cidade, estado..." />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">
                Confirmar
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </PurchasePageLayout>
  );
}
