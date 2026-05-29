"use client";

import { useState } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Checkbox } from "@/components/ui/checkbox";
import { Calendar } from "@/components/ui/calendar";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { CalendarIcon, ArrowLeft } from "lucide-react";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import Link from "next/link";

export default function NovaCampanhaPage() {
  const [formData, setFormData] = useState({
    name: "",
    description: "",
    type: "custom",
    segmentId: "",
    minDaysSinceLastPurchase: 0,
    maxDaysSinceLastPurchase: 3650,
    minLifetimeValue: 0,
    minRiskScore: 0,
    maxRiskScore: 100,
    hasInsurance: "both",
    startDate: null as Date | null,
    endDate: null as Date | null,
    maxDailySends: 100,
    cooldownDaysPerCustomer: 30,
    requiresHumanApproval: false,
    quietHourStart: 9,
    quietHourEnd: 18,
    messageTemplate: "",
    useNbaMessage: false,
    channel: "whatsapp",
  });

  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsSubmitting(true);

    try {
      const response = await fetch("/api/crm/campaigns", {
        method: "POST",
        headers: {
          "Content-Type": "application/json"
        },
        body: JSON.stringify({
          name: formData.name,
          description: formData.description,
          type: formData.type,
          segmentId: formData.segmentId || null,
          minDaysSinceLastPurchase: formData.minDaysSinceLastPurchase || null,
          maxDaysSinceLastPurchase: formData.maxDaysSinceLastPurchase || null,
          minLifetimeValue: formData.minLifetimeValue || null,
          minRiskScore: formData.minRiskScore || null,
          maxRiskScore: formData.maxRiskScore || null,
          hasInsurance: formData.hasInsurance || null,
          startDate: formData.startDate?.toISOString() || null,
          endDate: formData.endDate?.toISOString() || null,
          maxDailySends: formData.maxDailySends || null,
          cooldownDaysPerCustomer: formData.cooldownDaysPerCustomer || null,
          requiresHumanApproval: formData.requiresHumanApproval,
          quietHourStart: formData.quietHourStart || null,
          quietHourEnd: formData.quietHourEnd || null,
          messageTemplate: formData.messageTemplate,
          useNbaMessage: formData.useNbaMessage,
          channel: formData.channel,
        })
      });

      if (!response.ok) {
        throw new Error("Erro ao criar campanha");
      }

      // Redirect to campaigns list
      window.location.href = "/crm/campanhas";
    } catch (error) {
      console.error("Erro ao criar campanha:", error);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="min-h-screen bg-gradient-to-b from-slate-50 to-white dark:from-slate-950 dark:to-slate-900">
      <div className="max-w-4xl mx-auto p-6">
        {/* Header */}
        <div className="mb-6">
          <Link href="/crm/campanhas">
            <Button variant="ghost" className="mb-4">
              <ArrowLeft className="h-4 w-4 mr-2" />
              Voltar
            </Button>
          </Link>
          <h1 className="text-3xl font-bold">Nova Campanha</h1>
          <p className="text-muted-foreground mt-1">
            Configure sua campanha de marketing com segmentação e personalização
          </p>
        </div>

        {/* Form */}
        <form onSubmit={handleSubmit} className="space-y-6">
          {/* Informações Básicas */}
          <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-200 dark:border-slate-800 p-6 space-y-4">
            <h2 className="text-lg font-semibold border-b pb-2">Informações Básicas</h2>
            
            <div>
              <Label htmlFor="name">Nome da Campanha *</Label>
              <Input
                id="name"
                value={formData.name}
                onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                required
                placeholder="Ex: Promoção de Óculos de Sol"
              />
            </div>

            <div>
              <Label htmlFor="description">Descrição</Label>
              <Textarea
                id="description"
                value={formData.description}
                onChange={(e) => setFormData({ ...formData, description: e.target.value })}
                placeholder="Descreva o objetivo da campanha..."
                rows={3}
              />
            </div>

            <div>
              <Label htmlFor="type">Tipo de Campanha *</Label>
              <Select value={formData.type} onValueChange={(value) => setFormData({ ...formData, type: value })}>
                <SelectTrigger>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="custom">Customizada</SelectItem>
                  <SelectItem value="birthday">Aniversário</SelectItem>
                  <SelectItem value="reactivation">Reativação</SelectItem>
                  <SelectItem value="promotion">Promoção</SelectItem>
                </SelectContent>
              </Select>
            </div>

            <div>
              <Label htmlFor="channel">Canal *</Label>
              <Select value={formData.channel} onValueChange={(value) => setFormData({ ...formData, channel: value })}>
                <SelectTrigger>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="whatsapp">WhatsApp</SelectItem>
                  <SelectItem value="email">Email</SelectItem>
                  <SelectItem value="sms">SMS</SelectItem>
                </SelectContent>
              </Select>
            </div>
          </div>

          {/* Segmentação */}
          <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-200 dark:border-slate-800 p-6 space-y-4">
            <h2 className="text-lg font-semibold border-b pb-2">Segmentação</h2>
            
            <div>
              <Label htmlFor="segmentId">Segmento</Label>
              <Input
                id="segmentId"
                value={formData.segmentId}
                onChange={(e) => setFormData({ ...formData, segmentId: e.target.value })}
                placeholder="ID do segmento (opcional)"
              />
            </div>

            <div>
              <Label>Dias Desde Última Compra</Label>
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <Label htmlFor="minDays" className="text-sm">Mínimo</Label>
                  <Input
                    id="minDays"
                    type="number"
                    value={formData.minDaysSinceLastPurchase}
                    onChange={(e) => setFormData({ ...formData, minDaysSinceLastPurchase: parseInt(e.target.value) || 0 })}
                    min={0}
                    max={3650}
                  />
                </div>
                <div>
                  <Label htmlFor="maxDays" className="text-sm">Máximo</Label>
                  <Input
                    id="maxDays"
                    type="number"
                    value={formData.maxDaysSinceLastPurchase}
                    onChange={(e) => setFormData({ ...formData, maxDaysSinceLastPurchase: parseInt(e.target.value) || 3650 })}
                    min={0}
                    max={3650}
                  />
                </div>
              </div>
            </div>

            <div>
              <Label htmlFor="minLifetimeValue">Valor Mínimo de Vida (R$)</Label>
              <Input
                id="minLifetimeValue"
                type="number"
                step="0.01"
                value={formData.minLifetimeValue}
                onChange={(e) => setFormData({ ...formData, minLifetimeValue: parseFloat(e.target.value) || 0 })}
                min={0}
              />
            </div>

            <div>
              <Label>Pontuação de Risco</Label>
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <Label htmlFor="minRiskScore" className="text-sm">Mínimo</Label>
                  <Input
                    id="minRiskScore"
                    type="number"
                    value={formData.minRiskScore}
                    onChange={(e) => setFormData({ ...formData, minRiskScore: parseFloat(e.target.value) || 0 })}
                    min={0}
                    max={100}
                  />
                </div>
                <div>
                  <Label htmlFor="maxRiskScore" className="text-sm">Máximo</Label>
                  <Input
                    id="maxRiskScore"
                    type="number"
                    value={formData.maxRiskScore}
                    onChange={(e) => setFormData({ ...formData, maxRiskScore: parseFloat(e.target.value) || 100 })}
                    min={0}
                    max={100}
                  />
                </div>
              </div>
            </div>

            <div>
              <Label htmlFor="hasInsurance">Possui Seguro</Label>
              <Select value={formData.hasInsurance} onValueChange={(value) => setFormData({ ...formData, hasInsurance: value })}>
                <SelectTrigger>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="yes">Sim</SelectItem>
                  <SelectItem value="no">Não</SelectItem>
                  <SelectItem value="both">Ambos</SelectItem>
                </SelectContent>
              </Select>
            </div>
          </div>

          {/* Configurações de Envio */}
          <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-200 dark:border-slate-800 p-6 space-y-4">
            <h2 className="text-lg font-semibold border-b pb-2">Configurações de Envio</h2>
            
            <div className="grid grid-cols-2 gap-4">
              <div>
                <Label htmlFor="startDate">Data de Início</Label>
                <Popover>
                  <PopoverTrigger asChild>
                    <Button variant="outline" className="w-full justify-start">
                      <CalendarIcon className="mr-2 h-4 w-4" />
                      {formData.startDate ? format(formData.startDate, "dd/MM/yyyy", { locale: ptBR }) : "Selecione"}
                    </Button>
                  </PopoverTrigger>
                  <PopoverContent className="w-auto p-0">
                    <Calendar
                      mode="single"
                      selected={formData.startDate || undefined}
                      onSelect={(date) => setFormData({ ...formData, startDate: date ?? null })}
                      initialFocus
                    />
                  </PopoverContent>
                </Popover>
              </div>

              <div>
                <Label htmlFor="endDate">Data de Término</Label>
                <Popover>
                  <PopoverTrigger asChild>
                    <Button variant="outline" className="w-full justify-start">
                      <CalendarIcon className="mr-2 h-4 w-4" />
                      {formData.endDate ? format(formData.endDate, "dd/MM/yyyy", { locale: ptBR }) : "Selecione"}
                    </Button>
                  </PopoverTrigger>
                  <PopoverContent className="w-auto p-0">
                    <Calendar
                      mode="single"
                      selected={formData.endDate || undefined}
                      onSelect={(date) => setFormData({ ...formData, endDate: date ?? null })}
                      initialFocus
                    />
                  </PopoverContent>
                </Popover>
              </div>
            </div>

            <div>
              <Label htmlFor="maxDailySends">Envios Diários Máximos</Label>
              <Input
                id="maxDailySends"
                type="number"
                value={formData.maxDailySends}
                onChange={(e) => setFormData({ ...formData, maxDailySends: parseInt(e.target.value) || 100 })}
                min={1}
                max={10000}
              />
            </div>

            <div>
              <Label htmlFor="cooldownDaysPerCustomer">Cooldown por Cliente (dias)</Label>
              <Input
                id="cooldownDaysPerCustomer"
                type="number"
                value={formData.cooldownDaysPerCustomer}
                onChange={(e) => setFormData({ ...formData, cooldownDaysPerCustomer: parseInt(e.target.value) || 30 })}
                min={0}
                max={365}
              />
            </div>

            <div className="flex items-center space-x-2">
              <Checkbox
                id="requiresHumanApproval"
                checked={formData.requiresHumanApproval}
                onCheckedChange={(checked) => setFormData({ ...formData, requiresHumanApproval: checked as boolean })}
              />
              <Label htmlFor="requiresHumanApproval">Requer Aprovação Manual</Label>
            </div>
          </div>

          {/* Horário Silencioso */}
          <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-200 dark:border-slate-800 p-6 space-y-4">
            <h2 className="text-lg font-semibold border-b pb-2">Horário Silencioso</h2>
            
            <div className="grid grid-cols-2 gap-4">
              <div>
                <Label htmlFor="quietHourStart">Início (hora)</Label>
                <Input
                  id="quietHourStart"
                  type="number"
                  value={formData.quietHourStart}
                  onChange={(e) => setFormData({ ...formData, quietHourStart: parseInt(e.target.value) || 9 })}
                  min={0}
                  max={23}
                />
              </div>

              <div>
                <Label htmlFor="quietHourEnd">Término (hora)</Label>
                <Input
                  id="quietHourEnd"
                  type="number"
                  value={formData.quietHourEnd}
                  onChange={(e) => setFormData({ ...formData, quietHourEnd: parseInt(e.target.value) || 18 })}
                  min={0}
                  max={23}
                />
              </div>
            </div>
          </div>

          {/* Mensagem */}
          <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-200 dark:border-slate-800 p-6 space-y-4">
            <h2 className="text-lg font-semibold border-b pb-2">Mensagem</h2>
            
            <div>
              <Label htmlFor="messageTemplate">Template da Mensagem *</Label>
              <Textarea
                id="messageTemplate"
                value={formData.messageTemplate}
                onChange={(e) => setFormData({ ...formData, messageTemplate: e.target.value })}
                placeholder="Use {name} para o nome do cliente e {lifetime_value} para o valor de vida..."
                rows={4}
                required
              />
              <p className="text-xs text-muted-foreground mt-1">
                Variáveis disponíveis: {"{name}"}, {"{lifetime_value}"}
              </p>
            </div>

            <div className="flex items-center space-x-2">
              <Checkbox
                id="useNbaMessage"
                checked={formData.useNbaMessage}
                onCheckedChange={(checked) => setFormData({ ...formData, useNbaMessage: checked as boolean })}
              />
              <Label htmlFor="useNbaMessage">Usar Mensagem Gerada por IA (NBA)</Label>
            </div>
          </div>

          {/* Ações */}
          <div className="flex justify-end gap-3 pt-4 border-t">
            <Link href="/crm/campanhas">
              <Button type="button" variant="outline">
                Cancelar
              </Button>
            </Link>
            <Button type="submit" disabled={isSubmitting}>
              {isSubmitting ? "Criando..." : "Criar Campanha"}
            </Button>
          </div>
        </form>
      </div>
    </div>
  );
}
