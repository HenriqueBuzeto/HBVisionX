"use client";

import React, { useState } from "react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { masterDataApi } from "@/services/masterDataApi";
import { getFriendlyErrorMessage } from "@/lib/masterDataErrors";
import { toast } from "sonner";
import { Loader2, Plus } from "lucide-react";

export type QuickCreateEntity =
  | "brand"
  | "model"
  | "collection"
  | "frameMaterial"
  | "color"
  | "shape"
  | "lensManufacturer"
  | "lensLine"
  | "lensTreatment";

export interface QuickCreateContextProps {
  brandId?: string;
  brandName?: string;
  manufacturerId?: string;
  manufacturerName?: string;
}

interface QuickCreateDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  entity: QuickCreateEntity;
  initialName?: string;
  context?: QuickCreateContextProps;
  onSuccess: (created: { id: string; label: string; code?: string | null }) => void;
}

const ENTITY_CONFIG: Record<
  QuickCreateEntity,
  {
    title: string;
    description: string;
    showCode?: boolean;
    showColorHex?: boolean;
  }
> = {
  brand: {
    title: "Nova Marca",
    description: "Cadastre uma nova marca de produto no catálogo.",
    showCode: true
  },
  model: {
    title: "Novo Modelo",
    description: "Cadastre um novo modelo para a marca selecionada.",
    showCode: true
  },
  collection: {
    title: "Nova Coleção",
    description: "Cadastre uma nova coleção para agrupamento comercial.",
    showCode: false
  },
  frameMaterial: {
    title: "Novo Material de Armação",
    description: "Cadastre um material para armações ópticas.",
    showCode: true
  },
  color: {
    title: "Nova Cor",
    description: "Cadastre uma nova cor canônica no catálogo.",
    showCode: false,
    showColorHex: true
  },
  shape: {
    title: "Novo Formato de Armação",
    description: "Cadastre uma geometria/formato de armação.",
    showCode: true
  },
  lensManufacturer: {
    title: "Novo Fabricante de Lentes",
    description: "Cadastre um fabricante de lentes oftálmicas.",
    showCode: true
  },
  lensLine: {
    title: "Nova Linha de Lentes",
    description: "Cadastre uma linha comercial para o fabricante selecionado.",
    showCode: true
  },
  lensTreatment: {
    title: "Novo Tratamento de Lentes",
    description: "Cadastre um tratamento oftálmico (antirreflexo, filtro azul, etc.).",
    showCode: false
  }
};

export const QuickCreateDialog: React.FC<QuickCreateDialogProps> = ({
  open,
  onOpenChange,
  entity,
  initialName = "",
  context,
  onSuccess
}) => {
  const config = ENTITY_CONFIG[entity];
  const [name, setName] = useState(initialName);
  const [code, setCode] = useState("");
  const [hexCode, setHexCode] = useState("#000000");
  const [treatmentCategory, setTreatmentCategory] = useState("ANTI_REFLECTIVE");
  const [loading, setLoading] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  React.useEffect(() => {
    if (open) {
      setName(initialName);
      setCode("");
      setErrorMsg(null);
    }
  }, [open, initialName]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) {
      setErrorMsg("O nome é obrigatório.");
      return;
    }

    setLoading(true);
    setErrorMsg(null);

    try {
      let created: { id: string; label: string; code?: string | null };

      switch (entity) {
        case "brand": {
          const res = await masterDataApi.brands.create({
            name: name.trim(),
            code: code.trim() || undefined
          });
          created = { id: res.id, label: res.name, code: res.code };
          break;
        }
        case "model": {
          if (!context?.brandId) {
            throw new Error("Selecione uma marca antes de cadastrar um modelo.");
          }
          const res = await masterDataApi.models.create({
            brandId: context.brandId,
            name: name.trim(),
            code: code.trim() || name.trim().toUpperCase()
          });
          created = { id: res.id, label: `${res.code} - ${res.name}`, code: res.code };
          break;
        }
        case "collection": {
          const res = await masterDataApi.collections.create({
            name: name.trim()
          });
          created = { id: res.id, label: res.name };
          break;
        }
        case "frameMaterial": {
          const res = await masterDataApi.frameMaterials.create({
            name: name.trim(),
            code: code.trim() || undefined
          });
          created = { id: res.id, label: res.name, code: res.code };
          break;
        }
        case "color": {
          const res = await masterDataApi.colors.create({
            name: name.trim(),
            hexCode: hexCode.trim() || undefined
          });
          created = { id: res.id, label: res.name };
          break;
        }
        case "shape": {
          const res = await masterDataApi.shapes.create({
            name: name.trim(),
            code: code.trim() || undefined
          });
          created = { id: res.id, label: res.name, code: res.code };
          break;
        }
        case "lensManufacturer": {
          const res = await masterDataApi.lensManufacturers.create({
            name: name.trim(),
            code: code.trim() || undefined
          });
          created = { id: res.id, label: res.name, code: res.code };
          break;
        }
        case "lensLine": {
          if (!context?.manufacturerId) {
            throw new Error("Selecione um fabricante antes de cadastrar uma linha de lente.");
          }
          const res = await masterDataApi.lensLines.create({
            manufacturerId: context.manufacturerId,
            name: name.trim(),
            code: code.trim() || undefined
          });
          created = { id: res.id, label: res.name, code: res.code };
          break;
        }
        case "lensTreatment": {
          const res = await masterDataApi.lensTreatments.create({
            name: name.trim(),
            category: treatmentCategory
          });
          created = { id: res.id, label: res.name };
          break;
        }
        default:
          throw new Error("Tipo de entidade não suportado para Quick Create.");
      }

      toast.success(`${config.title} criada com sucesso.`);
      onSuccess(created);
      onOpenChange(false);
    } catch (err) {
      const msg = getFriendlyErrorMessage(err);
      setErrorMsg(msg);
      toast.error(msg);
    } finally {
      setLoading(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <form onSubmit={handleSubmit}>
          <DialogHeader>
            <DialogTitle className="text-base font-semibold">{config.title}</DialogTitle>
            <DialogDescription className="text-xs text-muted-foreground">
              {config.description}
            </DialogDescription>
          </DialogHeader>

          {context?.brandName && entity === "model" && (
            <div className="mt-3 rounded-md bg-muted/50 p-2 text-xs text-muted-foreground">
              Marca vinculada: <span className="font-semibold text-foreground">{context.brandName}</span>
            </div>
          )}

          {context?.manufacturerName && entity === "lensLine" && (
            <div className="mt-3 rounded-md bg-muted/50 p-2 text-xs text-muted-foreground">
              Fabricante vinculado: <span className="font-semibold text-foreground">{context.manufacturerName}</span>
            </div>
          )}

          {errorMsg && (
            <div className="mt-3 rounded-md bg-destructive/10 p-2.5 text-xs text-destructive font-medium">
              {errorMsg}
            </div>
          )}

          <div className="mt-4 space-y-3.5">
            <div className="space-y-1.5">
              <Label htmlFor="qc-name" className="text-xs font-medium">
                Nome <span className="text-destructive">*</span>
              </Label>
              <Input
                id="qc-name"
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder="Ex: Mormaii"
                className="h-8 text-xs"
                autoFocus
                disabled={loading}
              />
            </div>

            {config.showCode && (
              <div className="space-y-1.5">
                <Label htmlFor="qc-code" className="text-xs font-medium">
                  Código Secundário / Sigla {entity === "model" && <span className="text-destructive">*</span>}
                </Label>
                <Input
                  id="qc-code"
                  value={code}
                  onChange={(e) => setCode(e.target.value)}
                  placeholder="Ex: MOR or RB3025"
                  className="h-8 text-xs font-mono uppercase"
                  disabled={loading}
                />
              </div>
            )}

            {config.showColorHex && (
              <div className="space-y-1.5">
                <Label htmlFor="qc-hex" className="text-xs font-medium">
                  Amostra Visual (Cor Hex)
                </Label>
                <div className="flex items-center gap-2">
                  <input
                    type="color"
                    id="qc-hex-picker"
                    value={hexCode}
                    onChange={(e) => setHexCode(e.target.value)}
                    className="h-8 w-10 cursor-pointer rounded border border-input p-0.5 bg-background"
                    disabled={loading}
                  />
                  <Input
                    id="qc-hex"
                    value={hexCode}
                    onChange={(e) => setHexCode(e.target.value)}
                    placeholder="#000000"
                    className="h-8 text-xs font-mono"
                    disabled={loading}
                  />
                </div>
              </div>
            )}

            {entity === "lensTreatment" && (
              <div className="space-y-1.5">
                <Label htmlFor="qc-treatment-cat" className="text-xs font-medium">
                  Categoria de Tratamento
                </Label>
                <select
                  id="qc-treatment-cat"
                  value={treatmentCategory}
                  onChange={(e) => setTreatmentCategory(e.target.value)}
                  className="w-full h-8 rounded-md border border-input bg-background px-2 text-xs"
                  disabled={loading}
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

          <DialogFooter className="mt-5 gap-2">
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => onOpenChange(false)}
              disabled={loading}
              className="h-8 text-xs"
            >
              Cancelar
            </Button>
            <Button
              type="submit"
              size="sm"
              disabled={loading}
              className="h-8 text-xs gap-1.5"
            >
              {loading ? <Loader2 className="h-3.5 w-3.5 animate-spin" /> : <Plus className="h-3.5 w-3.5" />}
              Salvar e Selecionar
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
};
