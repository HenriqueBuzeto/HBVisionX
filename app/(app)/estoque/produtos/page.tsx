"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";
import { FinancialDrawer } from "@/components/financial/FinancialDrawer";

// Primitives
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";

// Icons
import { Plus, RefreshCcw, Star, Eye } from "lucide-react";
import { cn } from "@/lib/utils";
import { FinancialFilterState } from "@/components/financial/types";

type Product = {
  id: string;
  sku: string;
  ean: string;
  name: string;
  brand: string;
  collection: string;
  abcClass: "A" | "B" | "C";
  sphere?: number;
  cylinder?: number;
  axis?: number;
  bridge?: number;
  temple?: number;
  gender: string;
  status: "active" | "inactive";
};

export default function EstoqueProdutosPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [products, setProducts] = useState<Product[]>(
    [
      {
        id: "1",
        sku: "ARM-RAYBAN-5021",
        ean: "7891234567890",
        name: "Armação Ray-Ban Clubmaster 5021",
        brand: "Ray-Ban",
        collection: "Clubmaster",
        abcClass: "A",
        bridge: 21,
        temple: 145,
        gender: "Unissex",
        status: "active"
      },
      {
        id: "2",
        sku: "LEN-VARILUX-TRANS",
        ean: "7899876543210",
        name: "Lente Varilux Liberty Orma Transitions",
        brand: "Essilor",
        collection: "Varilux",
        abcClass: "B",
        sphere: -2.00,
        cylinder: -0.75,
        axis: 90,
        gender: "Geral",
        status: "active"
      }
    ]
  );

  const [selectedProduct, setSelectedProduct] = useState<Product | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);
  const [openCreate, setOpenCreate] = useState(false);

  // Form States
  const [newSku, setNewSku] = useState("");
  const [newName, setNewName] = useState("");
  const [newBrand, setNewBrand] = useState("");
  const [newEan, setNewEan] = useState("");
  const [newMinStock, setNewMinStock] = useState("2");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleCreate = () => {
    if (!newSku || !newName || !newBrand) {
      toast.error("Por favor, preencha SKU, Nome e Marca.");
      return;
    }

    const nextProd: Product = {
      id: Math.random().toString(),
      sku: newSku,
      ean: newEan,
      name: newName,
      brand: newBrand,
      collection: "Geral",
      abcClass: "C",
      gender: "Unissex",
      status: "active"
    };

    setProducts(prev => [nextProd, ...prev]);
    toast.success("Produto cadastrado com sucesso!");
    setOpenCreate(false);

    setNewSku("");
    setNewName("");
    setNewBrand("");
    setNewEan("");
    setNewMinStock("2");
  };

  const filteredProducts = useMemo(() => {
    const q = (filterState.searchQuery || "").trim().toLowerCase();
    return products.filter((p) => {
      if (q) {
        return p.name.toLowerCase().includes(q) || p.sku.toLowerCase().includes(q);
      }
      return true;
    });
  }, [products, filterState.searchQuery]);

  const columns: ColumnDef<Product>[] = [
    {
      id: "sku",
      header: "SKU / Código",
      cell: (row) => <span className="font-mono text-muted-foreground">{row.sku}</span>,
      enableSorting: true,
      sortingKey: "sku"
    },
    {
      id: "nome",
      header: "Nome do Produto",
      cell: (row) => (
        <div className="space-y-0.5">
          <div className="font-bold text-foreground">{row.name}</div>
          <div className="text-[10px] text-muted-foreground">{row.brand} • {row.collection}</div>
        </div>
      ),
      enableSorting: true,
      sortingKey: "name"
    },
    {
      id: "classe",
      header: "ABC",
      cell: (row) => (
        <span className={cn(
          "px-2 py-0.5 rounded-full text-[9px] font-bold",
          row.abcClass === "A" && "bg-emerald-500/10 text-emerald-500",
          row.abcClass === "B" && "bg-blue-500/10 text-blue-500",
          row.abcClass === "C" && "bg-muted text-muted-foreground"
        )}>
          Classe {row.abcClass}
        </span>
      ),
      enableSorting: true,
      sortingKey: "abcClass"
    },
    {
      id: "genero",
      header: "Gênero",
      cell: (row) => <span>{row.gender}</span>
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Cadastro de Produtos"
        description="Catalogação detalhada de armações, lentes oftálmicas, lentes de contato e acessórios ópticos."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Estoque", href: "/estoque/dashboard" },
          { label: "Produtos" }
        ]}
        pageKey="estoque-produtos"
        actions={
          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={loadData}
              className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center focus-visible:ring-2 focus-visible:ring-primary"
            >
              <RefreshCcw className="h-4 w-4" />
            </Button>
            <Button
              onClick={() => setOpenCreate(true)}
              size="sm"
              className="h-9 rounded-full px-4 font-semibold gap-1.5"
            >
              <Plus className="h-4 w-4" />
              Novo Produto
            </Button>
          </div>
        }
      />

      <FinancialFilters onChange={setFilterState} />

      <FinancialDataTable
        columns={columns}
        data={filteredProducts}
        onRowClick={(row) => {
          setSelectedProduct(row);
          setIsDrawerOpen(true);
        }}
      />

      {/* Drawer */}
      {selectedProduct && (
        <FinancialDrawer
          open={isDrawerOpen}
          onOpenChange={setIsDrawerOpen}
          title={selectedProduct.name}
          description="Consulte os parâmetros técnicos de órbita óptica e volumetria."
          tabs={[
            {
              value: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-3 bg-muted/20 dark:bg-white/[0.01] p-4 rounded-xl border border-border/40">
                    <div>
                      <span className="text-muted-foreground block mb-0.5">SKU</span>
                      <span className="font-mono font-bold">{selectedProduct.sku}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">EAN / Código</span>
                      <span className="font-mono font-bold">{selectedProduct.ean || "—"}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Classe Curva ABC</span>
                      <span className="font-bold">Classe {selectedProduct.abcClass}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Gênero</span>
                      <span className="font-bold">{selectedProduct.gender}</span>
                    </div>
                  </div>

                  {/* Optical details if lenses or frame */}
                  {(selectedProduct.sphere !== undefined || selectedProduct.bridge !== undefined) && (
                    <div className="space-y-2 bg-muted/15 p-4 rounded-xl border border-border/40">
                      <h4 className="font-bold text-[10px] uppercase text-muted-foreground tracking-wider">Parâmetros Ópticos</h4>
                      <div className="grid grid-cols-2 gap-3">
                        {selectedProduct.sphere !== undefined && (
                          <>
                            <div>Grau Esférico: <strong>{selectedProduct.sphere.toFixed(2)}</strong></div>
                            <div>Grau Cilíndrico: <strong>{selectedProduct.cylinder?.toFixed(2)}</strong></div>
                            <div>Eixo: <strong>{selectedProduct.axis}°</strong></div>
                          </>
                        )}
                        {selectedProduct.bridge !== undefined && (
                          <>
                            <div>Ponte: <strong>{selectedProduct.bridge} mm</strong></div>
                            <div>Haste: <strong>{selectedProduct.temple} mm</strong></div>
                          </>
                        )}
                      </div>
                    </div>
                  )}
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
              <DialogTitle className="text-base font-bold">Novo Produto</DialogTitle>
              <DialogDescription className="text-xs">Cadastre uma nova peça com códigos de rastreamento e propriedades gerais.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label className="text-muted-foreground block mb-1">SKU do Produto</label>
                <Input className="h-9 rounded-xl text-xs" value={newSku} onChange={(e) => setNewSku(e.target.value)} placeholder="Ex.: ARM-RAYBAN-5021" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Nome Comercial</label>
                <Input className="h-9 rounded-xl text-xs" value={newName} onChange={(e) => setNewName(e.target.value)} placeholder="Ray-Ban Wayfarer..." />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Marca</label>
                <Input className="h-9 rounded-xl text-xs" value={newBrand} onChange={(e) => setNewBrand(e.target.value)} placeholder="Ex.: Ray-Ban" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Código EAN</label>
                <Input className="h-9 rounded-xl text-xs" value={newEan} onChange={(e) => setNewEan(e.target.value)} placeholder="Código de barras..." />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Estoque Mínimo (Alerta)</label>
                <Input type="number" min="0" className="h-9 rounded-xl text-xs" value={newMinStock} onChange={(e) => setNewMinStock(e.target.value)} placeholder="Ex.: 2" />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">Confirmar</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
