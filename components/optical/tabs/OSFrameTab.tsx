"use client";

import React, { useState } from "react";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { Button } from "@/components/ui/button";
import { FrameCatalogSelect } from "../selectors/FrameCatalogSelect";

export default function OSFrameTab() {
  const [source, setSource] = useState("CUSTOMER_OWNED");
  const [catalogFrame, setCatalogFrame] = useState<{ productId: string; variantId: string } | null>(null);

  return (
    <div className="space-y-8 animate-in fade-in-50 max-w-4xl mx-auto">
      <div className="bg-muted/30 p-6 rounded-lg border">
        <RadioGroup value={source} onValueChange={setSource} className="flex flex-col md:flex-row gap-6 justify-center">
          <div className="flex items-center space-x-2">
            <RadioGroupItem value="CATALOG" id="r1" />
            <Label htmlFor="r1" className="cursor-pointer">Catálogo da Loja</Label>
          </div>
          <div className="flex items-center space-x-2">
            <RadioGroupItem value="CUSTOMER_OWNED" id="r2" />
            <Label htmlFor="r2" className="cursor-pointer">Armação do Cliente</Label>
          </div>
          <div className="flex items-center space-x-2">
            <RadioGroupItem value="EXTERNAL" id="r3" />
            <Label htmlFor="r3" className="cursor-pointer">Pedido Externo</Label>
          </div>
        </RadioGroup>
      </div>

      {source === "CATALOG" && (
        <div className="py-8">
          <Label className="mb-2 block text-center text-muted-foreground">Selecione uma armação do estoque</Label>
          <div className="max-w-md mx-auto">
            <FrameCatalogSelect value={catalogFrame} onChange={setCatalogFrame} />
          </div>
        </div>
      )}

      {(source === "CUSTOMER_OWNED" || source === "EXTERNAL") && (
        <div className="space-y-8">
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            <div className="space-y-2">
              <Label>Marca</Label>
              <Input placeholder="Ex: Ray-Ban" />
            </div>
            <div className="space-y-2">
              <Label>Modelo</Label>
              <Input placeholder="Ex: Aviator" />
            </div>
            <div className="space-y-2">
              <Label>Referência</Label>
              <Input placeholder="Ex: RB3025" />
            </div>
            <div className="space-y-2">
              <Label>Cor</Label>
              <Input placeholder="Ex: Dourado" />
            </div>
            <div className="space-y-2">
              <Label>Material</Label>
              <Input placeholder="Ex: Metal" />
            </div>
            <div className="space-y-2">
              <Label>Formato</Label>
              <Input placeholder="Ex: Piloto" />
            </div>
          </div>

          <div>
            <h3 className="font-bold border-b pb-2 mb-4">Medidas da Armação (Opcional)</h3>
            <div className="grid grid-cols-2 md:grid-cols-5 gap-4">
              <div className="space-y-2">
                <Label>A (Horizontal)</Label>
                <Input type="number" placeholder="mm" />
              </div>
              <div className="space-y-2">
                <Label>B (Vertical)</Label>
                <Input type="number" placeholder="mm" />
              </div>
              <div className="space-y-2">
                <Label>Ponte (DBL)</Label>
                <Input type="number" placeholder="mm" />
              </div>
              <div className="space-y-2">
                <Label>Diagonal (ED)</Label>
                <Input type="number" placeholder="mm" />
              </div>
              <div className="space-y-2">
                <Label>Haste</Label>
                <Input type="number" placeholder="mm" />
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
