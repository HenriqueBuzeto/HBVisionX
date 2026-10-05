"use client";

import React, { useState, useEffect } from "react";
import {
  masterDataApi,
  LensManufacturerDto,
  LensLineDto,
  LensDesignDto,
  LensMaterialDto,
  LensRefractiveIndexDto,
  LensTreatmentDto
} from "@/services/masterDataApi";
import { usePermissions } from "@/hooks/usePermissions";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Label } from "@/components/ui/label";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { MasterDataEditDrawer } from "@/components/master-data/MasterDataEditDrawer";
import { getFriendlyErrorMessage } from "@/lib/masterDataErrors";
import { toast } from "sonner";
import {
  Glasses,
  Plus,
  RefreshCw,
  Search,
  Building2,
  Workflow,
  Sparkles,
  Layers,
  Percent,
  ShieldCheck,
  ChevronRight
} from "lucide-react";
import { cn } from "@/lib/utils";

type LensTab = "manufacturers" | "designs" | "materials" | "indexes" | "treatments";

const TREATMENT_CATEGORY_LABELS: Record<string, string> = {
  ANTI_REFLECTIVE: "Antirreflexo",
  BLUE_FILTER: "Filtro Azul",
  PHOTOSENSITIVE: "Fotossensível",
  POLARIZED: "Polarizado",
  UV_PROTECTION: "Proteção UV",
  TINTING: "Coloração / Tintura"
};

export default function CatalogoLentesPage() {
  const { can } = usePermissions();
  const canManage = can("products.categories.manage");

  const [activeTab, setActiveTab] = useState<LensTab>("manufacturers");
  const [searchTerm, setSearchTerm] = useState("");
  const [loading, setLoading] = useState(false);

  // Manufacturers & Lines Master-Detail State
  const [manufacturers, setManufacturers] = useState<LensManufacturerDto[]>([]);
  const [selectedMfg, setSelectedMfg] = useState<LensManufacturerDto | null>(null);
  const [lines, setLines] = useState<LensLineDto[]>([]);
  const [linesLoading, setLinesLoading] = useState(false);

  // Other Tabs Datasets
  const [designs, setDesigns] = useState<LensDesignDto[]>([]);
  const [materials, setMaterials] = useState<LensMaterialDto[]>([]);
  const [indexes, setIndexes] = useState<LensRefractiveIndexDto[]>([]);
  const [treatments, setTreatments] = useState<LensTreatmentDto[]>([]);

  // Create Drawers State
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [createType, setCreateType] = useState<"mfg" | "line" | "treatment">("mfg");
  const [name, setName] = useState("");
  const [code, setCode] = useState("");
  const [treatmentCategory, setTreatmentCategory] = useState("ANTI_REFLECTIVE");
  const [isSaving, setIsSaving] = useState(false);

  const loadData = async () => {
    setLoading(true);
    try {
      if (activeTab === "manufacturers") {
        const res = await masterDataApi.lookups.lensManufacturers({ activeOnly: false });
        setManufacturers(res);
        if (selectedMfg) {
          const refreshed = res.find((m) => m.id === selectedMfg.id);
          setSelectedMfg(refreshed || res[0] || null);
        } else if (res.length > 0) {
          setSelectedMfg(res[0]);
        }
      } else if (activeTab === "designs") {
        const res = await masterDataApi.lookups.lensDesigns({ activeOnly: false });
        setDesigns(res);
      } else if (activeTab === "materials") {
        const res = await masterDataApi.lookups.lensMaterials({ activeOnly: false });
        setMaterials(res);
      } else if (activeTab === "indexes") {
        const res = await masterDataApi.lookups.lensRefractiveIndexes({ activeOnly: false });
        setIndexes(res);
      } else if (activeTab === "treatments") {
        const res = await masterDataApi.lookups.lensTreatments({ activeOnly: false });
        setTreatments(res);
      }
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err, "Erro ao carregar catálogo de lentes."));
    } finally {
      setLoading(false);
    }
  };

  const loadLines = async (mfgId: string) => {
    setLinesLoading(true);
    try {
      const res = await masterDataApi.lookups.lensLines({ manufacturerId: mfgId, activeOnly: false });
      setLines(res);
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err, "Erro ao carregar linhas do fabricante."));
    } finally {
      setLinesLoading(false);
    }
  };

  useEffect(() => {
    loadData();
  }, [activeTab]);

  useEffect(() => {
    if (activeTab === "manufacturers" && selectedMfg) {
      loadLines(selectedMfg.id);
    }
  }, [selectedMfg?.id, activeTab]);

  const handleOpenCreateMfg = () => {
    setCreateType("mfg");
    setName("");
    setCode("");
    setDrawerOpen(true);
  };

  const handleOpenCreateLine = () => {
    if (!selectedMfg) return;
    setCreateType("line");
    setName("");
    setCode("");
    setDrawerOpen(true);
  };

  const handleOpenCreateTreatment = () => {
    setCreateType("treatment");
    setName("");
    setTreatmentCategory("ANTI_REFLECTIVE");
    setDrawerOpen(true);
  };

  const handleSave = async () => {
    if (!name.trim()) {
      toast.error("O nome é obrigatório.");
      return;
    }

    setIsSaving(true);
    try {
      if (createType === "mfg") {
        await masterDataApi.lensManufacturers.create({
          name: name.trim(),
          code: code.trim() || undefined
        });
        toast.success("Fabricante de lentes cadastrado.");
        await loadData();
      } else if (createType === "line") {
        if (!selectedMfg) return;
        await masterDataApi.lensLines.create({
          manufacturerId: selectedMfg.id,
          name: name.trim(),
          code: code.trim() || undefined
        });
        toast.success("Linha comercial cadastrada.");
        await loadLines(selectedMfg.id);
      } else if (createType === "treatment") {
        await masterDataApi.lensTreatments.create({
          name: name.trim(),
          category: treatmentCategory
        });
        toast.success("Tratamento cadastrado com sucesso.");
        await loadData();
      }
      setDrawerOpen(false);
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const filteredDesigns = designs.filter((d) =>
    d.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
    (d.code && d.code.toLowerCase().includes(searchTerm.toLowerCase()))
  );

  const filteredMaterials = materials.filter((m) =>
    m.name.toLowerCase().includes(searchTerm.toLowerCase())
  );

  const filteredIndexes = indexes.filter((i) =>
    i.label.toLowerCase().includes(searchTerm.toLowerCase()) ||
    String(i.value).includes(searchTerm)
  );

  const filteredTreatments = treatments.filter((t) =>
    t.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
    t.category.toLowerCase().includes(searchTerm.toLowerCase())
  );

  return (
    <div className="flex-1 space-y-4 p-4 md:p-6 bg-background">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 border-b border-border pb-4">
        <div>
          <div className="flex items-center gap-2">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/10 text-primary">
              <Glasses className="h-4 w-4" />
            </div>
            <h1 className="text-lg font-bold text-foreground tracking-tight">
              Catálogo de Lentes Oftálmicas
            </h1>
          </div>
          <p className="text-xs text-muted-foreground mt-0.5">
            Central integrada de fabricantes, linhas, designs, materiais, índices de refração e tratamentos
          </p>
        </div>

        {canManage && (
          <div className="flex items-center gap-2">
            {activeTab === "manufacturers" && (
              <Button
                type="button"
                size="sm"
                onClick={handleOpenCreateMfg}
                className="h-8 text-xs gap-1.5 shadow-sm"
              >
                <Plus className="h-3.5 w-3.5" />
                Novo Fabricante
              </Button>
            )}
            {activeTab === "treatments" && (
              <Button
                type="button"
                size="sm"
                onClick={handleOpenCreateTreatment}
                className="h-8 text-xs gap-1.5 shadow-sm"
              >
                <Plus className="h-3.5 w-3.5" />
                Novo Tratamento
              </Button>
            )}
          </div>
        )}
      </div>

      <Tabs value={activeTab} onValueChange={(v) => { setActiveTab(v as LensTab); setSearchTerm(""); }}>
        <div className="flex flex-col sm:flex-row items-center justify-between gap-2.5 border-b border-border pb-2">
          <TabsList className="h-8 p-0.5 bg-muted/60">
            <TabsTrigger value="manufacturers" className="text-xs px-3 h-7 gap-1.5">
              <Building2 className="h-3.5 w-3.5" />
              Fabricantes &amp; Linhas
            </TabsTrigger>
            <TabsTrigger value="designs" className="text-xs px-3 h-7 gap-1.5">
              <Workflow className="h-3.5 w-3.5" />
              Designs / Tipos
            </TabsTrigger>
            <TabsTrigger value="materials" className="text-xs px-3 h-7 gap-1.5">
              <Layers className="h-3.5 w-3.5" />
              Materiais
            </TabsTrigger>
            <TabsTrigger value="indexes" className="text-xs px-3 h-7 gap-1.5">
              <Percent className="h-3.5 w-3.5" />
              Índices de Refração
            </TabsTrigger>
            <TabsTrigger value="treatments" className="text-xs px-3 h-7 gap-1.5">
              <ShieldCheck className="h-3.5 w-3.5" />
              Tratamentos
            </TabsTrigger>
          </TabsList>

          {activeTab !== "manufacturers" && (
            <div className="flex items-center gap-2 w-full sm:w-auto">
              <div className="relative w-full sm:w-64">
                <Search className="absolute left-2.5 top-1/2 -translate-y-1/2 h-3.5 w-3.5 text-muted-foreground" />
                <Input
                  type="text"
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                  placeholder="Pesquisar..."
                  className="h-7 pl-8 text-xs bg-card"
                />
              </div>
            </div>
          )}
        </div>

        {/* Tab 1: Fabricantes & Linhas (Master-Detail) */}
        <TabsContent value="manufacturers" className="mt-4">
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-4">
            {/* Esquerda: Fabricantes */}
            <div className="lg:col-span-5 flex flex-col border border-border rounded-lg bg-card shadow-xs overflow-hidden">
              <div className="p-3 border-b border-border bg-muted/20 flex items-center justify-between">
                <span className="text-xs font-semibold text-foreground flex items-center gap-1.5">
                  <Building2 className="h-3.5 w-3.5 text-primary" />
                  Fabricantes ({manufacturers.length})
                </span>
                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  onClick={loadData}
                  disabled={loading}
                  className="h-6 w-6 p-0 text-muted-foreground hover:text-foreground"
                >
                  <RefreshCw className={cn("h-3 w-3", loading && "animate-spin")} />
                </Button>
              </div>

              <div className="divide-y divide-border/60 max-h-[500px] overflow-y-auto">
                {loading ? (
                  <div className="p-3 space-y-2">
                    <Skeleton className="h-9 w-full" />
                    <Skeleton className="h-9 w-full" />
                  </div>
                ) : manufacturers.length === 0 ? (
                  <div className="p-6 text-center text-xs text-muted-foreground">
                    Nenhum fabricante de lente cadastrado.
                  </div>
                ) : (
                  manufacturers.map((m) => {
                    const isSelected = selectedMfg?.id === m.id;
                    return (
                      <div
                        key={m.id}
                        onClick={() => setSelectedMfg(m)}
                        className={cn(
                          "flex items-center justify-between p-3 cursor-pointer transition-colors text-xs select-none",
                          isSelected
                            ? "bg-primary/10 border-l-4 border-l-primary font-semibold text-foreground"
                            : "hover:bg-muted/40 text-foreground"
                        )}
                      >
                        <div className="flex items-center gap-1.5 truncate">
                          <span className="truncate">{m.name}</span>
                          {m.code && (
                            <Badge variant="outline" className="font-mono text-[9px] px-1 py-0 h-4">
                              {m.code}
                            </Badge>
                          )}
                        </div>
                        <ChevronRight className="h-3.5 w-3.5 text-muted-foreground opacity-50" />
                      </div>
                    );
                  })
                )}
              </div>
            </div>

            {/* Direita: Linhas do Fabricante */}
            <div className="lg:col-span-7 flex flex-col border border-border rounded-lg bg-card shadow-xs overflow-hidden">
              <div className="p-3 border-b border-border bg-muted/20 flex items-center justify-between">
                <div>
                  <span className="text-xs font-semibold text-foreground flex items-center gap-1.5">
                    <Workflow className="h-3.5 w-3.5 text-blue-600 dark:text-blue-400" />
                    Linhas de {selectedMfg ? selectedMfg.name : "..."} ({lines.length})
                  </span>
                  <span className="text-[10px] text-muted-foreground block mt-0.5">
                    Linhas comerciais associadas estritamente a este fabricante
                  </span>
                </div>

                {canManage && selectedMfg && (
                  <Button
                    type="button"
                    size="sm"
                    onClick={handleOpenCreateLine}
                    className="h-7 text-xs gap-1.5"
                  >
                    <Plus className="h-3 w-3" />
                    Nova Linha
                  </Button>
                )}
              </div>

              <div className="divide-y divide-border/60 max-h-[500px] overflow-y-auto">
                {!selectedMfg ? (
                  <div className="p-8 text-center text-xs text-muted-foreground">
                    Selecione um fabricante à esquerda.
                  </div>
                ) : linesLoading ? (
                  <div className="p-3 space-y-2">
                    <Skeleton className="h-8 w-full" />
                    <Skeleton className="h-8 w-full" />
                  </div>
                ) : lines.length === 0 ? (
                  <div className="p-8 text-center text-xs text-muted-foreground">
                    Nenhuma linha cadastrada para <strong>&quot;{selectedMfg.name}&quot;</strong>.
                  </div>
                ) : (
                  lines.map((l) => (
                    <div
                      key={l.id}
                      className="flex items-center justify-between p-3 hover:bg-muted/30 transition-colors text-xs text-foreground"
                    >
                      <div className="flex items-center gap-1.5 font-medium">
                        <span>{l.name}</span>
                        {l.code && (
                          <Badge variant="outline" className="font-mono text-[9px] px-1 py-0 h-4">
                            {l.code}
                          </Badge>
                        )}
                      </div>
                      <Badge variant={l.isActive ? "outline" : "secondary"} className="text-[9.5px] px-1.5 py-0">
                        {l.isActive ? "Ativo" : "Inativo"}
                      </Badge>
                    </div>
                  ))
                )}
              </div>
            </div>
          </div>
        </TabsContent>

        {/* Tab 2: Designs / Tipos de Lente */}
        <TabsContent value="designs" className="mt-4">
          <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
            <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2 text-[11px] font-semibold text-muted-foreground border-b border-border">
              <div className="col-span-8">Design / Tipo de Lente</div>
              <div className="col-span-2 text-center">Código</div>
              <div className="col-span-2 text-right">Status</div>
            </div>
            {filteredDesigns.map((d) => (
              <div key={d.id} className="grid grid-cols-12 gap-2 px-4 py-2.5 items-center border-b border-border/60 text-xs text-foreground">
                <div className="col-span-8 font-medium">{d.name}</div>
                <div className="col-span-2 text-center font-mono text-muted-foreground">{d.code || "—"}</div>
                <div className="col-span-2 text-right">
                  <Badge variant="outline" className="text-[9.5px] px-1.5 py-0 text-emerald-700 bg-emerald-50 border-emerald-200">
                    Canônico
                  </Badge>
                </div>
              </div>
            ))}
          </div>
        </TabsContent>

        {/* Tab 3: Materiais */}
        <TabsContent value="materials" className="mt-4">
          <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
            <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2 text-[11px] font-semibold text-muted-foreground border-b border-border">
              <div className="col-span-6">Material de Lente</div>
              <div className="col-span-3 text-center">Índice Padrão</div>
              <div className="col-span-3 text-center">Número Abbe</div>
            </div>
            {filteredMaterials.map((m) => (
              <div key={m.id} className="grid grid-cols-12 gap-2 px-4 py-2.5 items-center border-b border-border/60 text-xs text-foreground">
                <div className="col-span-6 font-medium">{m.name}</div>
                <div className="col-span-3 text-center font-mono text-muted-foreground">
                  {m.defaultIndex ? m.defaultIndex.toFixed(2) : "—"}
                </div>
                <div className="col-span-3 text-center font-mono text-muted-foreground">
                  {m.abbeValue ? m.abbeValue.toFixed(1) : "—"}
                </div>
              </div>
            ))}
          </div>
        </TabsContent>

        {/* Tab 4: Índices de Refração */}
        <TabsContent value="indexes" className="mt-4">
          <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
            <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2 text-[11px] font-semibold text-muted-foreground border-b border-border">
              <div className="col-span-4 font-mono">Valor Canônico</div>
              <div className="col-span-6">Identificador Comercial</div>
              <div className="col-span-2 text-center">Ordem</div>
            </div>
            {filteredIndexes.map((idx) => (
              <div key={idx.id} className="grid grid-cols-12 gap-2 px-4 py-2.5 items-center border-b border-border/60 text-xs text-foreground">
                <div className="col-span-4 font-mono font-bold text-foreground">
                  {idx.value.toFixed(2)}
                </div>
                <div className="col-span-6 text-muted-foreground">
                  {idx.label}
                </div>
                <div className="col-span-2 text-center font-mono text-muted-foreground">
                  {idx.sortOrder}
                </div>
              </div>
            ))}
          </div>
        </TabsContent>

        {/* Tab 5: Tratamentos */}
        <TabsContent value="treatments" className="mt-4">
          <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
            <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2 text-[11px] font-semibold text-muted-foreground border-b border-border">
              <div className="col-span-6">Nome do Tratamento</div>
              <div className="col-span-4">Categoria Canônica</div>
              <div className="col-span-2 text-right">Status</div>
            </div>
            {filteredTreatments.map((t) => (
              <div key={t.id} className="grid grid-cols-12 gap-2 px-4 py-2.5 items-center border-b border-border/60 text-xs text-foreground">
                <div className="col-span-6 font-medium">{t.name}</div>
                <div className="col-span-4">
                  <Badge variant="outline" className="text-[10px] font-normal">
                    {TREATMENT_CATEGORY_LABELS[t.category] || t.category}
                  </Badge>
                </div>
                <div className="col-span-2 text-right">
                  <Badge variant={t.isActive ? "outline" : "secondary"} className="text-[9.5px] px-1.5 py-0">
                    {t.isActive ? "Ativo" : "Inativo"}
                  </Badge>
                </div>
              </div>
            ))}
          </div>
        </TabsContent>
      </Tabs>

      {/* Drawer Create */}
      <MasterDataEditDrawer
        open={drawerOpen}
        onOpenChange={setDrawerOpen}
        title={
          createType === "mfg"
            ? "Novo Fabricante de Lentes"
            : createType === "line"
            ? `Nova Linha de ${selectedMfg?.name || ""}`
            : "Novo Tratamento de Lentes"
        }
        description="Cadastro técnico no catálogo de lentes oftálmicas."
        onSave={handleSave}
        isSaving={isSaving}
        canSave={canManage}
      >
        <div className="space-y-4">
          <div className="space-y-1.5">
            <Label htmlFor="lens-name" className="text-xs font-medium">
              Nome <span className="text-destructive">*</span>
            </Label>
            <Input
              id="lens-name"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="Ex: Essilor, Varilux Comfort, Crizal Sapphire..."
              className="h-8 text-xs"
              autoFocus
            />
          </div>

          {createType !== "treatment" && (
            <div className="space-y-1.5">
              <Label htmlFor="lens-code" className="text-xs font-medium">
                Código Secundário / Sigla
              </Label>
              <Input
                id="lens-code"
                value={code}
                onChange={(e) => setCode(e.target.value)}
                placeholder="Ex: ESL, VAR-COM..."
                className="h-8 text-xs font-mono uppercase"
              />
            </div>
          )}

          {createType === "treatment" && (
            <div className="space-y-1.5">
              <Label htmlFor="treatment-cat" className="text-xs font-medium">
                Categoria Canônica
              </Label>
              <select
                id="treatment-cat"
                value={treatmentCategory}
                onChange={(e) => setTreatmentCategory(e.target.value)}
                className="w-full h-8 rounded-md border border-input bg-background px-2 text-xs"
              >
                <option value="ANTI_REFLECTIVE">Antirreflexo</option>
                <option value="BLUE_FILTER">Filtro Azul</option>
                <option value="PHOTOSENSITIVE">Fotossensível</option>
                <option value="POLARIZED">Polarizado</option>
                <option value="UV_PROTECTION">Proteção UV</option>
                <option value="TINTING">Coloração / Tintura</option>
              </select>
            </div>
          )}
        </div>
      </MasterDataEditDrawer>
    </div>
  );
}
