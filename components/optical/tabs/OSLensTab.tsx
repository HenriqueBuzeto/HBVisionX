"use client";

import React, { useState } from "react";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Switch } from "@/components/ui/switch";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";

export default function OSLensTab() {
  const [differentEyes, setDifferentEyes] = useState(false);

  const LensForm = ({ title }: { title?: string }) => (
    <div className="space-y-6 bg-muted/20 p-6 rounded-lg border">
      {title && <h3 className="font-bold border-b pb-2">{title}</h3>}
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
        <div className="space-y-2">
          <Label>Tipo de Visão</Label>
          <Select>
            <SelectTrigger><SelectValue placeholder="Selecione" /></SelectTrigger>
            <SelectContent>
              <SelectItem value="SIMPLES">Visão Simples</SelectItem>
              <SelectItem value="MULTIFOCAL">Multifocal</SelectItem>
              <SelectItem value="BIFOCAL">Bifocal</SelectItem>
              <SelectItem value="OCUPACIONAL">Ocupacional</SelectItem>
            </SelectContent>
          </Select>
        </div>
        <div className="space-y-2">
          <Label>Fabricante</Label>
          <Select>
            <SelectTrigger><SelectValue placeholder="Selecione" /></SelectTrigger>
            <SelectContent>
              <SelectItem value="ESSILOR">Essilor</SelectItem>
              <SelectItem value="HOYA">Hoya</SelectItem>
              <SelectItem value="ZEISS">Zeiss</SelectItem>
              <SelectItem value="GENERIC">Genérica</SelectItem>
            </SelectContent>
          </Select>
        </div>
        <div className="space-y-2">
          <Label>Linha / Design</Label>
          <Input placeholder="Ex: Varilux Comfort" />
        </div>
        <div className="space-y-2">
          <Label>Material</Label>
          <Select>
            <SelectTrigger><SelectValue placeholder="Selecione" /></SelectTrigger>
            <SelectContent>
              <SelectItem value="RESINA">Resina</SelectItem>
              <SelectItem value="POLICARBONATO">Policarbonato</SelectItem>
              <SelectItem value="TRIVEX">Trivex</SelectItem>
              <SelectItem value="ALTO_INDICE">Alto Índice</SelectItem>
            </SelectContent>
          </Select>
        </div>
        <div className="space-y-2">
          <Label>Índice de Refração</Label>
          <Input placeholder="Ex: 1.50, 1.67" />
        </div>
        <div className="space-y-2">
          <Label>Tratamento (Antirreflexo)</Label>
          <Input placeholder="Ex: Crizal Rock" />
        </div>
        <div className="space-y-2">
          <Label>Fotossensível?</Label>
          <Select>
            <SelectTrigger><SelectValue placeholder="Selecione" /></SelectTrigger>
            <SelectContent>
              <SelectItem value="NO">Não</SelectItem>
              <SelectItem value="TRANSITIONS">Transitions</SelectItem>
              <SelectItem value="PHOTOFUSION">PhotoFusion</SelectItem>
              <SelectItem value="SENSITY">Sensity</SelectItem>
            </SelectContent>
          </Select>
        </div>
        <div className="space-y-2">
          <Label>Cor</Label>
          <Input placeholder="Ex: Cinza, Marrom" />
        </div>
        <div className="space-y-2">
          <Label>Diâmetro</Label>
          <Input type="number" placeholder="mm" />
        </div>
      </div>
      <div className="space-y-2">
        <Label>Observações da Lente</Label>
        <Textarea placeholder="Especificações adicionais..." className="resize-none" rows={2} />
      </div>
    </div>
  );

  return (
    <div className="space-y-8 animate-in fade-in-50 max-w-5xl mx-auto">
      <div className="flex items-center justify-between bg-muted p-4 rounded-lg">
        <div>
          <h3 className="font-medium">Lentes Assimétricas</h3>
          <p className="text-sm text-muted-foreground">Ative para configurar lentes diferentes por olho.</p>
        </div>
        <Switch checked={differentEyes} onCheckedChange={setDifferentEyes} />
      </div>

      {!differentEyes ? (
        <LensForm title="Configuração Conjunta (OD / OE)" />
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-8">
          <LensForm title="Olho Direito (OD)" />
          <LensForm title="Olho Esquerdo (OE)" />
        </div>
      )}
    </div>
  );
}
