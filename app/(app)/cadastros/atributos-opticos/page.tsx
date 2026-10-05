"use client";

import React, { useState, useEffect } from "react";
import {
  masterDataApi,
  FrameMaterialDto,
  CatalogColorDto,
  FrameShapeDto,
  CatalogGenderDto,
  FrameMountTypeDto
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
  SlidersHorizontal,
  Plus,
  RefreshCw,
  Search,
  Palette,
  Shapes,
  Users2,
  Wrench,
  Boxes
} from "lucide-react";
import { cn } from "@/lib/utils";

type OpticalTab = "materials" | "colors" | "shapes" | "genders" | "mountTypes";

export default function AtributosOpticosPage() {
  const { can } = usePermissions();
  const canManage = can("products.categories.manage");

  const [activeTab, setActiveTab] = useState<OpticalTab>("materials");
  const [searchTerm, setSearchTerm] = useState("");
  const [loading, setLoading] = useState(false);

  // Datasets
  const [materials, setMaterials] = useState<FrameMaterialDto[]>([]);
  const [colors, setColors] = useState<CatalogColorDto[]>([]);
  const [shapes, setShapes] = useState<FrameShapeDto[]>([]);
  const [genders, setGenders] = useState<CatalogGenderDto[]>([]);
  const [mountTypes, setMountTypes] = useState<FrameMountTypeDto[]>([]);

  // Create Drawer State
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [name, setName] = useState("");
  const [code, setCode] = useState("");
  const [hexCode, setHexCode] = useState("#000000");
  const [isSaving, setIsSaving] = useState(false);

  const loadData = async () => {
    setLoading(true);
    try {
      if (activeTab === "materials") {
        const res = await masterDataApi.lookups.frameMaterials({ activeOnly: false });
        setMaterials(res);
      } else if (activeTab === "colors") {
        const res = await masterDataApi.lookups.colors({ activeOnly: false });
        setColors(res);
      } else if (activeTab === "shapes") {
        const res = await masterDataApi.lookups.shapes({ activeOnly: false });
        setShapes(res);
      } else if (activeTab === "genders") {
        const res = await masterDataApi.lookups.genders({ activeOnly: false });
        setGenders(res);
      } else if (activeTab === "mountTypes") {
        const res = await masterDataApi.lookups.mountTypes({ activeOnly: false });
        setMountTypes(res);
      }
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err, "Erro ao carregar atributos ópticos."));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData();
  }, [activeTab]);

  const handleOpenCreate = () => {
    setName("");
    setCode("");
    setHexCode("#000000");
    setDrawerOpen(true);
  };

  const handleSave = async () => {
    if (!name.trim()) {
      toast.error("O nome é obrigatório.");
      return;
    }

    setIsSaving(true);
    try {
      if (activeTab === "materials") {
        await masterDataApi.frameMaterials.create({
          name: name.trim(),
          code: code.trim() || undefined
        });
        toast.success("Material cadastrado com sucesso.");
      } else if (activeTab === "colors") {
        await masterDataApi.colors.create({
          name: name.trim(),
          hexCode: hexCode.trim() || undefined
        });
        toast.success("Cor cadastrada com sucesso.");
      } else if (activeTab === "shapes") {
        await masterDataApi.shapes.create({
          name: name.trim(),
          code: code.trim() || undefined
        });
        toast.success("Formato cadastrado com sucesso.");
      }
      setDrawerOpen(false);
      await loadData();
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const filteredMaterials = materials.filter(
    (m) =>
      m.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
      (m.code && m.code.toLowerCase().includes(searchTerm.toLowerCase()))
  );

  const filteredColors = colors.filter(
    (c) =>
      c.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
      (c.hexCode && c.hexCode.toLowerCase().includes(searchTerm.toLowerCase()))
  );

  const filteredShapes = shapes.filter(
    (s) =>
      s.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
      (s.code && s.code.toLowerCase().includes(searchTerm.toLowerCase()))
  );

  const filteredGenders = genders.filter(
    (g) =>
      g.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
      g.code.toLowerCase().includes(searchTerm.toLowerCase())
  );

  const filteredMountTypes = mountTypes.filter(
    (m) =>
      m.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
      (m.code && m.code.toLowerCase().includes(searchTerm.toLowerCase()))
  );

  return (
    <div className="flex-1 space-y-4 p-4 md:p-6 bg-background">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 border-b border-border pb-4">
        <div>
          <div className="flex items-center gap-2">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/10 text-primary">
              <SlidersHorizontal className="h-4 w-4" />
            </div>
            <h1 className="text-lg font-bold text-foreground tracking-tight">
              Atributos Ópticos
            </h1>
          </div>
          <p className="text-xs text-muted-foreground mt-0.5">
            Central única integrada de especificações técnicas para armações e produtos ópticos
          </p>
        </div>

        {canManage && activeTab !== "genders" && activeTab !== "mountTypes" && (
          <Button
            type="button"
            size="sm"
            onClick={handleOpenCreate}
            className="h-8 text-xs gap-1.5 shadow-sm"
          >
            <Plus className="h-3.5 w-3.5" />
            {activeTab === "materials" && "Novo Material"}
            {activeTab === "colors" && "Nova Cor"}
            {activeTab === "shapes" && "Novo Formato"}
          </Button>
        )}
      </div>

      <Tabs value={activeTab} onValueChange={(v) => { setActiveTab(v as OpticalTab); setSearchTerm(""); }}>
        <div className="flex flex-col sm:flex-row items-center justify-between gap-2.5 border-b border-border pb-2">
          <TabsList className="h-8 p-0.5 bg-muted/60">
            <TabsTrigger value="materials" className="text-xs px-3 h-7 gap-1.5">
              <Boxes className="h-3.5 w-3.5" />
              Materiais
            </TabsTrigger>
            <TabsTrigger value="colors" className="text-xs px-3 h-7 gap-1.5">
              <Palette className="h-3.5 w-3.5" />
              Cores
            </TabsTrigger>
            <TabsTrigger value="shapes" className="text-xs px-3 h-7 gap-1.5">
              <Shapes className="h-3.5 w-3.5" />
              Formatos
            </TabsTrigger>
            <TabsTrigger value="genders" className="text-xs px-3 h-7 gap-1.5">
              <Users2 className="h-3.5 w-3.5" />
              Gêneros
            </TabsTrigger>
            <TabsTrigger value="mountTypes" className="text-xs px-3 h-7 gap-1.5">
              <Wrench className="h-3.5 w-3.5" />
              Tipos de Montagem
            </TabsTrigger>
          </TabsList>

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

            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={loadData}
              disabled={loading}
              className="h-7 w-7 p-0 text-muted-foreground hover:text-foreground"
              title="Recarregar"
            >
              <RefreshCw className={cn("h-3.5 w-3.5", loading && "animate-spin")} />
            </Button>
          </div>
        </div>

        {/* Tab 1: Materiais */}
        <TabsContent value="materials" className="mt-4">
          <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
            <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2 text-[11px] font-semibold text-muted-foreground border-b border-border">
              <div className="col-span-8">Nome do Material</div>
              <div className="col-span-2 text-center">Código</div>
              <div className="col-span-2 text-right">Status</div>
            </div>
            {loading ? (
              <div className="p-4 space-y-2">
                <Skeleton className="h-8 w-full" />
                <Skeleton className="h-8 w-full" />
              </div>
            ) : filteredMaterials.length === 0 ? (
              <div className="p-6 text-center text-xs text-muted-foreground">Nenhum material encontrado.</div>
            ) : (
              <div className="divide-y divide-border/60">
                {filteredMaterials.map((m) => (
                  <div key={m.id} className="grid grid-cols-12 gap-2 px-4 py-2 items-center text-xs text-foreground">
                    <div className="col-span-8 font-medium">{m.name}</div>
                    <div className="col-span-2 text-center font-mono text-muted-foreground">{m.code || "—"}</div>
                    <div className="col-span-2 text-right">
                      <Badge variant={m.isActive ? "outline" : "secondary"} className="text-[9.5px] px-1.5 py-0">
                        {m.isActive ? "Ativo" : "Inativo"}
                      </Badge>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </TabsContent>

        {/* Tab 2: Cores */}
        <TabsContent value="colors" className="mt-4">
          <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
            <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2 text-[11px] font-semibold text-muted-foreground border-b border-border">
              <div className="col-span-6">Nome Canônico da Cor</div>
              <div className="col-span-4 text-center">Amostra Visual / Hex</div>
              <div className="col-span-2 text-right">Status</div>
            </div>
            {loading ? (
              <div className="p-4 space-y-2">
                <Skeleton className="h-8 w-full" />
                <Skeleton className="h-8 w-full" />
              </div>
            ) : filteredColors.length === 0 ? (
              <div className="p-6 text-center text-xs text-muted-foreground">Nenhuma cor encontrada.</div>
            ) : (
              <div className="divide-y divide-border/60">
                {filteredColors.map((c) => (
                  <div key={c.id} className="grid grid-cols-12 gap-2 px-4 py-2 items-center text-xs text-foreground">
                    <div className="col-span-6 font-medium">{c.name}</div>
                    <div className="col-span-4 flex items-center justify-center gap-2">
                      {c.hexCode ? (
                        <>
                          <div
                            className="h-4 w-4 rounded-full border border-black/20 shadow-xs"
                            style={{ backgroundColor: c.hexCode }}
                          />
                          <span className="font-mono text-[10px] text-muted-foreground uppercase">{c.hexCode}</span>
                        </>
                      ) : (
                        <span className="text-muted-foreground text-[10px]">Sem amostra</span>
                      )}
                    </div>
                    <div className="col-span-2 text-right">
                      <Badge variant={c.isActive ? "outline" : "secondary"} className="text-[9.5px] px-1.5 py-0">
                        {c.isActive ? "Ativo" : "Inativo"}
                      </Badge>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </TabsContent>

        {/* Tab 3: Formatos */}
        <TabsContent value="shapes" className="mt-4">
          <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
            <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2 text-[11px] font-semibold text-muted-foreground border-b border-border">
              <div className="col-span-8">Formato de Armação</div>
              <div className="col-span-2 text-center">Código</div>
              <div className="col-span-2 text-right">Status</div>
            </div>
            {loading ? (
              <div className="p-4 space-y-2">
                <Skeleton className="h-8 w-full" />
                <Skeleton className="h-8 w-full" />
              </div>
            ) : filteredShapes.length === 0 ? (
              <div className="p-6 text-center text-xs text-muted-foreground">Nenhum formato encontrado.</div>
            ) : (
              <div className="divide-y divide-border/60">
                {filteredShapes.map((s) => (
                  <div key={s.id} className="grid grid-cols-12 gap-2 px-4 py-2 items-center text-xs text-foreground">
                    <div className="col-span-8 font-medium">{s.name}</div>
                    <div className="col-span-2 text-center font-mono text-muted-foreground">{s.code || "—"}</div>
                    <div className="col-span-2 text-right">
                      <Badge variant={s.isActive ? "outline" : "secondary"} className="text-[9.5px] px-1.5 py-0">
                        {s.isActive ? "Ativo" : "Inativo"}
                      </Badge>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </TabsContent>

        {/* Tab 4: Gêneros (Canônicos de Domínio) */}
        <TabsContent value="genders" className="mt-4">
          <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
            <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2 text-[11px] font-semibold text-muted-foreground border-b border-border">
              <div className="col-span-8">Gênero Canônico</div>
              <div className="col-span-2 text-center">Código Canônico</div>
              <div className="col-span-2 text-right">Status</div>
            </div>
            {loading ? (
              <div className="p-4 space-y-2">
                <Skeleton className="h-8 w-full" />
                <Skeleton className="h-8 w-full" />
              </div>
            ) : filteredGenders.length === 0 ? (
              <div className="p-6 text-center text-xs text-muted-foreground">Nenhum gênero cadastrado.</div>
            ) : (
              <div className="divide-y divide-border/60">
                {filteredGenders.map((g) => (
                  <div key={g.id} className="grid grid-cols-12 gap-2 px-4 py-2.5 items-center text-xs text-foreground">
                    <div className="col-span-8 font-medium">{g.name}</div>
                    <div className="col-span-2 text-center font-mono text-muted-foreground">{g.code}</div>
                    <div className="col-span-2 text-right">
                      <Badge variant="outline" className="text-[9.5px] px-1.5 py-0 text-emerald-700 bg-emerald-50 border-emerald-200">
                        Canônico
                      </Badge>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </TabsContent>

        {/* Tab 5: Tipos de Montagem */}
        <TabsContent value="mountTypes" className="mt-4">
          <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
            <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2 text-[11px] font-semibold text-muted-foreground border-b border-border">
              <div className="col-span-8">Tipo de Montagem de Armação</div>
              <div className="col-span-2 text-center">Código Canônico</div>
              <div className="col-span-2 text-right">Status</div>
            </div>
            {loading ? (
              <div className="p-4 space-y-2">
                <Skeleton className="h-8 w-full" />
                <Skeleton className="h-8 w-full" />
              </div>
            ) : filteredMountTypes.length === 0 ? (
              <div className="p-6 text-center text-xs text-muted-foreground">Nenhum tipo de montagem encontrado.</div>
            ) : (
              <div className="divide-y divide-border/60">
                {filteredMountTypes.map((m) => (
                  <div key={m.id} className="grid grid-cols-12 gap-2 px-4 py-2.5 items-center text-xs text-foreground">
                    <div className="col-span-8 font-medium">{m.name}</div>
                    <div className="col-span-2 text-center font-mono text-muted-foreground">{m.code || "—"}</div>
                    <div className="col-span-2 text-right">
                      <Badge variant="outline" className="text-[9.5px] px-1.5 py-0 text-emerald-700 bg-emerald-50 border-emerald-200">
                        Canônico
                      </Badge>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </TabsContent>
      </Tabs>

      {/* Drawer Create */}
      <MasterDataEditDrawer
        open={drawerOpen}
        onOpenChange={setDrawerOpen}
        title={
          activeTab === "materials"
            ? "Novo Material de Armação"
            : activeTab === "colors"
            ? "Nova Cor Canônica"
            : "Novo Formato de Armação"
        }
        description="Cadastro de especificação técnica no catálogo de atributos ópticos."
        onSave={handleSave}
        isSaving={isSaving}
        canSave={canManage}
      >
        <div className="space-y-4">
          <div className="space-y-1.5">
            <Label htmlFor="attr-name" className="text-xs font-medium">
              Nome <span className="text-destructive">*</span>
            </Label>
            <Input
              id="attr-name"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="Ex: Acetato, Tartaruga, Retangular..."
              className="h-8 text-xs"
              autoFocus
            />
          </div>

          {activeTab !== "colors" && (
            <div className="space-y-1.5">
              <Label htmlFor="attr-code" className="text-xs font-medium">
                Código Secundário / Sigla
              </Label>
              <Input
                id="attr-code"
                value={code}
                onChange={(e) => setCode(e.target.value)}
                placeholder="Ex: ACET, RET..."
                className="h-8 text-xs font-mono uppercase"
              />
            </div>
          )}

          {activeTab === "colors" && (
            <div className="space-y-1.5">
              <Label htmlFor="attr-hex" className="text-xs font-medium">
                Amostra Visual (Cor Hex)
              </Label>
              <div className="flex items-center gap-2">
                <input
                  type="color"
                  id="attr-hex-picker"
                  value={hexCode}
                  onChange={(e) => setHexCode(e.target.value)}
                  className="h-8 w-10 cursor-pointer rounded border border-input p-0.5 bg-background"
                />
                <Input
                  id="attr-hex"
                  value={hexCode}
                  onChange={(e) => setHexCode(e.target.value)}
                  placeholder="#000000"
                  className="h-8 text-xs font-mono"
                />
              </div>
            </div>
          )}
        </div>
      </MasterDataEditDrawer>
    </div>
  );
}
