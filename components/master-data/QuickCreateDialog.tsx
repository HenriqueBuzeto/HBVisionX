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
        <form onSubmit={handleSubmit} className="space-y-4">
          <DialogHeader className="pb-1 border-b border-slate-100">
            <DialogTitle className="text-base font-bold text-slate-900 tracking-tight">{config.title}</DialogTitle>
            <DialogDescription className="text-xs text-slate-500 mt-1">
              {config.description}
            </DialogDescription>
          </DialogHeader>

          {context?.brandName && entity === "model" && (
            <div className="rounded-lg bg-slate-50 border border-slate-200/80 p-2.5 text-xs text-slate-600">
              Marca vinculada: <span className="font-semibold text-slate-900">{context.brandName}</span>
            </div>
          )}

          {context?.manufacturerName && entity === "lensLine" && (
            <div className="rounded-lg bg-slate-50 border border-slate-200/80 p-2.5 text-xs text-slate-600">
              Fabricante vinculado: <span className="font-semibold text-slate-900">{context.manufacturerName}</span>
            </div>
          )}

          {errorMsg && (
            <div className="rounded-lg bg-rose-50 border border-rose-200 p-2.5 text-xs text-rose-700 font-medium">
              {errorMsg}
            </div>
          )}

          <div className="space-y-3.5 pt-1">
            <div className="space-y-1.5">
              <Label htmlFor="qc-name" className="text-xs font-semibold text-slate-700">
                Nome <span className="text-rose-500">*</span>
              </Label>
              <Input
                id="qc-name"
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder="Ex: Mormaii"
                className="h-9 text-xs bg-white border-slate-300 focus-visible:ring-primary/20"
                autoFocus
                disabled={loading}
              />
            </div>

            {config.showCode && (
              <div className="space-y-1.5">
                <Label htmlFor="qc-code" className="text-xs font-semibold text-slate-700">
                  Código Secundário / Sigla {entity === "model" && <span className="text-rose-500">*</span>}
                </Label>
                <Input
                  id="qc-code"
                  value={code}
                  onChange={(e) => setCode(e.target.value)}
                  placeholder="Ex: MOR or RB3025"
                  className="h-9 text-xs font-mono uppercase bg-white border-slate-300 focus-visible:ring-primary/20"
                  disabled={loading}
                />
              </div>
            )}

            {config.showColorHex && (
              <div className="space-y-1.5">
                <Label htmlFor="qc-hex" className="text-xs font-semibold text-slate-700">
                  Amostra Visual (Cor Hex)
                </Label>
                <div className="flex items-center gap-2">
                  <input
                    type="color"
                    id="qc-hex-picker"
                    value={hexCode}
                    onChange={(e) => setHexCode(e.target.value)}
                    className="h-9 w-12 cursor-pointer rounded-lg border border-slate-300 p-1 bg-white shadow-2xs"
                    disabled={loading}
                  />
                  <Input
                    id="qc-hex"
                    value={hexCode}
                    onChange={(e) => setHexCode(e.target.value)}
                    placeholder="#000000"
                    className="h-9 text-xs font-mono bg-white border-slate-300"
                    disabled={loading}
                  />
                </div>
              </div>
            )}

            {entity === "lensTreatment" && (
              <div className="space-y-1.5">
                <Label htmlFor="qc-treatment-cat" className="text-xs font-semibold text-slate-700">
                  Categoria de Tratamento
                </Label>
                <select
                  id="qc-treatment-cat"
                  value={treatmentCategory}
                  onChange={(e) => setTreatmentCategory(e.target.value)}
                  className="w-full h-9 rounded-lg border border-slate-300 bg-white px-2.5 text-xs text-slate-800"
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

          <DialogFooter className="pt-3 mt-4 border-t border-slate-100 flex items-center justify-end gap-2">
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => onOpenChange(false)}
              disabled={loading}
              className="h-9 px-3.5 text-xs text-slate-700 border-slate-300 hover:bg-slate-50"
            >
              Cancelar
            </Button>
            <Button
              type="submit"
              size="sm"
              disabled={loading}
              className="h-9 px-4 text-xs font-semibold gap-1.5 shadow-sm"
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
