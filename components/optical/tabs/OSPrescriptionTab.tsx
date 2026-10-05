"use client";

import React from "react";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Switch } from "@/components/ui/switch";
import { Textarea } from "@/components/ui/textarea";

export default function OSPrescriptionTab() {
  return (
    <div className="space-y-8 animate-in fade-in-50">
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4 bg-muted/50 p-4 rounded-md">
        <div className="space-y-2">
          <Label>Data da Receita</Label>
          <Input type="date" />
        </div>
        <div className="space-y-2">
          <Label>Validade</Label>
          <Input type="date" />
        </div>
        <div className="space-y-2">
          <Label>Prescritor</Label>
          <Input placeholder="Nome do médico" />
        </div>
        <div className="space-y-2">
          <Label>Registro (CRM)</Label>
          <Input placeholder="000000-UF" />
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-8">
        <div className="md:col-span-1 hidden md:block">
          <div className="h-8"></div>
          <div className="space-y-6 text-sm font-medium text-muted-foreground mt-4 text-right pr-4">
            <div className="h-10 flex items-center justify-end">Esférico (ESF)</div>
            <div className="h-10 flex items-center justify-end">Cilindro (CIL)</div>
            <div className="h-10 flex items-center justify-end">Eixo</div>
            <div className="h-10 flex items-center justify-end">Adição</div>
            <div className="mt-8 mb-2 font-bold text-foreground">Prisma Horizontal</div>
            <div className="h-10 flex items-center justify-end">Valor</div>
            <div className="h-10 flex items-center justify-end">Base</div>
            <div className="mt-8 mb-2 font-bold text-foreground">Prisma Vertical</div>
            <div className="h-10 flex items-center justify-end">Valor</div>
            <div className="h-10 flex items-center justify-end">Base</div>
          </div>
        </div>

        {/* OLHO DIREITO */}
        <div className="space-y-6">
          <h3 className="font-bold text-center border-b pb-2">Olho Direito (OD)</h3>
          <div className="space-y-6">
            <div className="flex flex-col md:hidden"><Label className="mb-2">Esférico</Label></div>
            <Input type="number" step="0.25" placeholder="0.00" className="text-center font-mono text-lg" />
            
            <div className="flex flex-col md:hidden"><Label className="mb-2">Cilindro</Label></div>
            <Input type="number" step="0.25" placeholder="0.00" className="text-center font-mono text-lg" />
            
            <div className="flex flex-col md:hidden"><Label className="mb-2">Eixo</Label></div>
            <Input type="number" step="1" min="1" max="180" placeholder="-" className="text-center font-mono text-lg" />
            
            <div className="flex flex-col md:hidden"><Label className="mb-2">Adição</Label></div>
            <Input type="number" step="0.25" min="0" placeholder="0.00" className="text-center font-mono text-lg" />
            
            <div className="h-6 md:h-10"></div>
            
            <div className="flex flex-col md:hidden"><Label className="mb-2">Prisma Hor. Valor</Label></div>
            <Input type="number" step="0.25" min="0" placeholder="0.00" className="text-center font-mono text-lg" />
            <Select>
              <SelectTrigger><SelectValue placeholder="Base" /></SelectTrigger>
              <SelectContent>
                <SelectItem value="IN">Base Nasal (IN)</SelectItem>
                <SelectItem value="OUT">Base Temporal (OUT)</SelectItem>
              </SelectContent>
            </Select>

            <div className="h-6 md:h-10"></div>
            
            <div className="flex flex-col md:hidden"><Label className="mb-2">Prisma Vert. Valor</Label></div>
            <Input type="number" step="0.25" min="0" placeholder="0.00" className="text-center font-mono text-lg" />
            <Select>
              <SelectTrigger><SelectValue placeholder="Base" /></SelectTrigger>
              <SelectContent>
                <SelectItem value="UP">Base Superior (UP)</SelectItem>
                <SelectItem value="DOWN">Base Inferior (DOWN)</SelectItem>
              </SelectContent>
            </Select>
          </div>
        </div>

        {/* OLHO ESQUERDO */}
        <div className="space-y-6">
          <h3 className="font-bold text-center border-b pb-2">Olho Esquerdo (OE)</h3>
          <div className="space-y-6">
            <div className="flex flex-col md:hidden"><Label className="mb-2">Esférico</Label></div>
            <Input type="number" step="0.25" placeholder="0.00" className="text-center font-mono text-lg" />
            
            <div className="flex flex-col md:hidden"><Label className="mb-2">Cilindro</Label></div>
            <Input type="number" step="0.25" placeholder="0.00" className="text-center font-mono text-lg" />
            
            <div className="flex flex-col md:hidden"><Label className="mb-2">Eixo</Label></div>
            <Input type="number" step="1" min="1" max="180" placeholder="-" className="text-center font-mono text-lg" />
            
            <div className="flex flex-col md:hidden"><Label className="mb-2">Adição</Label></div>
            <Input type="number" step="0.25" min="0" placeholder="0.00" className="text-center font-mono text-lg" />
            
            <div className="h-6 md:h-10"></div>
            
            <div className="flex flex-col md:hidden"><Label className="mb-2">Prisma Hor. Valor</Label></div>
            <Input type="number" step="0.25" min="0" placeholder="0.00" className="text-center font-mono text-lg" />
            <Select>
              <SelectTrigger><SelectValue placeholder="Base" /></SelectTrigger>
              <SelectContent>
                <SelectItem value="IN">Base Nasal (IN)</SelectItem>
                <SelectItem value="OUT">Base Temporal (OUT)</SelectItem>
              </SelectContent>
            </Select>

            <div className="h-6 md:h-10"></div>
            
            <div className="flex flex-col md:hidden"><Label className="mb-2">Prisma Vert. Valor</Label></div>
            <Input type="number" step="0.25" min="0" placeholder="0.00" className="text-center font-mono text-lg" />
            <Select>
              <SelectTrigger><SelectValue placeholder="Base" /></SelectTrigger>
              <SelectContent>
                <SelectItem value="UP">Base Superior (UP)</SelectItem>
                <SelectItem value="DOWN">Base Inferior (DOWN)</SelectItem>
              </SelectContent>
            </Select>
          </div>
        </div>
      </div>

      <div className="space-y-2 mt-8 border-t pt-6">
        <Label>Observações Clínicas</Label>
        <Textarea placeholder="Informações adicionais da receita..." className="resize-none" rows={3} />
      </div>
    </div>
  );
}
