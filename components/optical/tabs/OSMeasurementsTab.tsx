"use client";

import React from "react";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

export default function OSMeasurementsTab() {
  return (
    <div className="space-y-8 animate-in fade-in-50 max-w-4xl mx-auto">
      <div className="grid grid-cols-1 md:grid-cols-3 gap-8 text-center">
        <div className="md:col-span-1 hidden md:block">
          <div className="h-8"></div>
          <div className="space-y-6 text-sm font-medium text-muted-foreground mt-4 text-right pr-4">
            <div className="h-10 flex items-center justify-end">DNP (mm)</div>
            <div className="h-10 flex items-center justify-end">Altura (mm)</div>
          </div>
        </div>

        <div className="space-y-6">
          <h3 className="font-bold border-b pb-2">Olho Direito (OD)</h3>
          <div className="space-y-6">
            <div className="relative">
              <Input type="number" step="0.5" placeholder="0.0" className="text-center font-mono text-lg pr-8" />
              <span className="absolute right-3 top-2.5 text-sm text-muted-foreground">mm</span>
            </div>
            <div className="relative">
              <Input type="number" step="0.5" placeholder="0.0" className="text-center font-mono text-lg pr-8" />
              <span className="absolute right-3 top-2.5 text-sm text-muted-foreground">mm</span>
            </div>
          </div>
        </div>

        <div className="space-y-6">
          <h3 className="font-bold border-b pb-2">Olho Esquerdo (OE)</h3>
          <div className="space-y-6">
            <div className="relative">
              <Input type="number" step="0.5" placeholder="0.0" className="text-center font-mono text-lg pr-8" />
              <span className="absolute right-3 top-2.5 text-sm text-muted-foreground">mm</span>
            </div>
            <div className="relative">
              <Input type="number" step="0.5" placeholder="0.0" className="text-center font-mono text-lg pr-8" />
              <span className="absolute right-3 top-2.5 text-sm text-muted-foreground">mm</span>
            </div>
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-8 border-t pt-8 mt-8 text-center max-w-lg mx-auto">
        <div className="space-y-2">
          <Label>DP Binocular Longe</Label>
          <div className="relative">
            <Input type="number" step="0.5" placeholder="0.0" className="text-center font-mono text-lg pr-8 bg-muted" readOnly />
            <span className="absolute right-3 top-2.5 text-sm text-muted-foreground">mm</span>
          </div>
          <p className="text-xs text-muted-foreground">Calculado automaticamente</p>
        </div>
        <div className="space-y-2">
          <Label>DP Binocular Perto</Label>
          <div className="relative">
            <Input type="number" step="0.5" placeholder="0.0" className="text-center font-mono text-lg pr-8" />
            <span className="absolute right-3 top-2.5 text-sm text-muted-foreground">mm</span>
          </div>
        </div>
      </div>
    </div>
  );
}
