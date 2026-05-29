"use client";

import { useState, useEffect } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Checkbox } from "@/components/ui/checkbox";
import { Calendar } from "@/components/ui/calendar";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { CalendarIcon, X, Sparkles, Target, Clock, MessageSquare, Users, Settings } from "lucide-react";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import { createPortal } from "react-dom";

interface CreateCampaignModalProps {
  isOpen: boolean;
  onClose: () => void;
  onCreate: (data: any) => Promise<void>;
}

export function CreateCampaignModal({ isOpen, onClose, onCreate }: CreateCampaignModalProps) {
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
  const [activeTab, setActiveTab] = useState("basic");
  const [portalContainer, setPortalContainer] = useState<HTMLElement | null>(null);

  useEffect(() => {
    if (isOpen && !portalContainer) {
      const container = document.createElement("div");
      container.id = "modal-portal";
      document.body.appendChild(container);
      setPortalContainer(container);
    }

    return () => {
      if (portalContainer && document.body.contains(portalContainer)) {
        document.body.removeChild(portalContainer);
        setPortalContainer(null);
      }
    };
  }, [isOpen, portalContainer]);

  const handleSubmit = async () => {
    setIsSubmitting(true);

    try {
      await onCreate({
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
      });
      onClose();
      // Reset form
      setFormData({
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
        startDate: null,
        endDate: null,
        maxDailySends: 100,
        cooldownDaysPerCustomer: 30,
        requiresHumanApproval: false,
        quietHourStart: 9,
        quietHourEnd: 18,
        messageTemplate: "",
        useNbaMessage: false,
        channel: "whatsapp",
      });
    } catch (error) {
      console.error("Erro ao criar campanha:", error);
    } finally {
      setIsSubmitting(false);
    }
  };

  if (!isOpen || !portalContainer) return null;

  return createPortal(
    <div className="fixed inset-0 bg-black/60 backdrop-blur-sm flex items-center justify-center z-[9999] p-4">
      <div className="bg-white dark:bg-slate-900 rounded-2xl shadow-2xl max-w-5xl w-full max-h-[90vh] overflow-hidden flex flex-col relative">
        {/* Header */}
        <div className="bg-gradient-to-r from-blue-600 to-indigo-600 dark:from-blue-700 dark:to-indigo-700 px-6 py-4 flex items-center justify-between">
          <div>
            <h2 className="text-2xl font-bold text-white flex items-center gap-2">
              <Sparkles className="h-6 w-6" />
              Nova Campanha
            </h2>
            <p className="text-blue-100 text-sm mt-1">Configure sua campanha de marketing</p>
          </div>
          <Button
            variant="ghost"
            size="icon"
            onClick={onClose}
            className="text-white hover:bg-white/20"
          >
            <X className="h-5 w-5" />
          </Button>
        </div>

        {/* Tabs */}
        <div className="bg-slate-100 dark:bg-slate-800 px-6 py-3 border-b border-slate-200 dark:border-slate-700">
          <div className="flex gap-2">
            <Button
              variant={activeTab === "basic" ? "default" : "ghost"}
              size="sm"
              onClick={() => setActiveTab("basic")}
              className={activeTab === "basic" ? "bg-white dark:bg-slate-700 text-blue-600 dark:text-blue-400 shadow-sm" : "text-slate-600 dark:text-slate-400 hover:bg-white/50 dark:hover:bg-slate-700/50"}
            >
              <Settings className="h-4 w-4 mr-2" />
              Básico
            </Button>
            <Button
              variant={activeTab === "segmentation" ? "default" : "ghost"}
              size="sm"
              onClick={() => setActiveTab("segmentation")}
              className={activeTab === "segmentation" ? "bg-white dark:bg-slate-700 text-blue-600 dark:text-blue-400 shadow-sm" : "text-slate-600 dark:text-slate-400 hover:bg-white/50 dark:hover:bg-slate-700/50"}
            >
              <Target className="h-4 w-4 mr-2" />
              Segmentação
            </Button>
            <Button
              variant={activeTab === "schedule" ? "default" : "ghost"}
              size="sm"
              onClick={() => setActiveTab("schedule")}
              className={activeTab === "schedule" ? "bg-white dark:bg-slate-700 text-blue-600 dark:text-blue-400 shadow-sm" : "text-slate-600 dark:text-slate-400 hover:bg-white/50 dark:hover:bg-slate-700/50"}
            >
              <Clock className="h-4 w-4 mr-2" />
              Agendamento
            </Button>
            <Button
              variant={activeTab === "message" ? "default" : "ghost"}
              size="sm"
              onClick={() => setActiveTab("message")}
              className={activeTab === "message" ? "bg-white dark:bg-slate-700 text-blue-600 dark:text-blue-400 shadow-sm" : "text-slate-600 dark:text-slate-400 hover:bg-white/50 dark:hover:bg-slate-700/50"}
            >
              <MessageSquare className="h-4 w-4 mr-2" />
              Mensagem
            </Button>
          </div>
        </div>

        {/* Content */}
        <div className="flex-1 overflow-y-auto p-6">
          <div className="space-y-6">
            {/* Básico */}
            {activeTab === "basic" && (
              <div className="space-y-6">
                <div className="bg-gradient-to-br from-blue-50 to-indigo-50 dark:from-blue-950/30 dark:to-indigo-950/30 rounded-xl p-6 border border-blue-200 dark:border-blue-800">
                  <h3 className="text-lg font-semibold mb-4 flex items-center gap-2">
                    <Settings className="h-5 w-5 text-blue-600 dark:text-blue-400" />
                    Informações Básicas
                  </h3>
                  
                  <div className="space-y-4">
                    <div>
                      <Label htmlFor="name" className="text-sm font-medium">Nome da Campanha *</Label>
                      <Input
                        id="name"
                        value={formData.name}
                        onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                        required
                        placeholder="Ex: Promoção de Óculos de Sol"
                        className="mt-1.5"
                      />
                    </div>

                    <div>
                      <Label htmlFor="description" className="text-sm font-medium">Descrição</Label>
                      <Textarea
                        id="description"
                        value={formData.description}
                        onChange={(e) => setFormData({ ...formData, description: e.target.value })}
                        placeholder="Descreva o objetivo da campanha..."
                        rows={3}
                        className="mt-1.5"
                      />
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                      <div>
                        <Label htmlFor="type" className="text-sm font-medium">Tipo de Campanha *</Label>
                        <Select value={formData.type} onValueChange={(value) => setFormData({ ...formData, type: value })}>
                          <SelectTrigger className="mt-1.5">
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
                        <Label htmlFor="channel" className="text-sm font-medium">Canal *</Label>
                        <Select value={formData.channel} onValueChange={(value) => setFormData({ ...formData, channel: value })}>
                          <SelectTrigger className="mt-1.5">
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
                  </div>
                </div>
              </div>
            )}

            {/* Segmentação */}
            {activeTab === "segmentation" && (
              <div className="space-y-6">
                <div className="bg-gradient-to-br from-emerald-50 to-teal-50 dark:from-emerald-950/30 dark:to-teal-950/30 rounded-xl p-6 border border-emerald-200 dark:border-emerald-800">
                  <h3 className="text-lg font-semibold mb-4 flex items-center gap-2">
                    <Target className="h-5 w-5 text-emerald-600 dark:text-emerald-400" />
                    Segmentação de Clientes
                  </h3>
                  
                  <div className="space-y-4">
                    <div>
                      <Label htmlFor="segmentId" className="text-sm font-medium">Segmento</Label>
                      <Input
                        id="segmentId"
                        value={formData.segmentId}
                        onChange={(e) => setFormData({ ...formData, segmentId: e.target.value })}
                        placeholder="ID do segmento (opcional)"
                        className="mt-1.5"
                      />
                    </div>

                    <div className="bg-white dark:bg-slate-800 rounded-lg p-4 border border-slate-200 dark:border-slate-700">
                      <Label className="text-sm font-medium mb-3 block">Dias Desde Última Compra</Label>
                      <div className="grid grid-cols-2 gap-4">
                        <div>
                          <Label htmlFor="minDays" className="text-xs text-muted-foreground">Mínimo</Label>
                          <Input
                            id="minDays"
                            type="number"
                            value={formData.minDaysSinceLastPurchase}
                            onChange={(e) => setFormData({ ...formData, minDaysSinceLastPurchase: parseInt(e.target.value) || 0 })}
                            min={0}
                            max={3650}
                            className="mt-1"
                          />
                        </div>
                        <div>
                          <Label htmlFor="maxDays" className="text-xs text-muted-foreground">Máximo</Label>
                          <Input
                            id="maxDays"
                            type="number"
                            value={formData.maxDaysSinceLastPurchase}
                            onChange={(e) => setFormData({ ...formData, maxDaysSinceLastPurchase: parseInt(e.target.value) || 3650 })}
                            min={0}
                            max={3650}
                            className="mt-1"
                          />
                        </div>
                      </div>
                    </div>

                    <div className="bg-white dark:bg-slate-800 rounded-lg p-4 border border-slate-200 dark:border-slate-700">
                      <Label htmlFor="minLifetimeValue" className="text-sm font-medium mb-3 block">Valor Mínimo de Vida (R$)</Label>
                      <Input
                        id="minLifetimeValue"
                        type="number"
                        step="0.01"
                        value={formData.minLifetimeValue}
                        onChange={(e) => setFormData({ ...formData, minLifetimeValue: parseFloat(e.target.value) || 0 })}
                        min={0}
                        className="mt-1"
                      />
                    </div>

                    <div className="bg-white dark:bg-slate-800 rounded-lg p-4 border border-slate-200 dark:border-slate-700">
                      <Label className="text-sm font-medium mb-3 block">Pontuação de Risco</Label>
                      <div className="grid grid-cols-2 gap-4">
                        <div>
                          <Label htmlFor="minRiskScore" className="text-xs text-muted-foreground">Mínimo</Label>
                          <Input
                            id="minRiskScore"
                            type="number"
                            value={formData.minRiskScore}
                            onChange={(e) => setFormData({ ...formData, minRiskScore: parseFloat(e.target.value) || 0 })}
                            min={0}
                            max={100}
                            className="mt-1"
                          />
                        </div>
                        <div>
                          <Label htmlFor="maxRiskScore" className="text-xs text-muted-foreground">Máximo</Label>
                          <Input
                            id="maxRiskScore"
                            type="number"
                            value={formData.maxRiskScore}
                            onChange={(e) => setFormData({ ...formData, maxRiskScore: parseFloat(e.target.value) || 100 })}
                            min={0}
                            max={100}
                            className="mt-1"
                          />
                        </div>
                      </div>
                    </div>

                    <div>
                      <Label htmlFor="hasInsurance" className="text-sm font-medium">Possui Seguro</Label>
                      <Select value={formData.hasInsurance} onValueChange={(value) => setFormData({ ...formData, hasInsurance: value })}>
                        <SelectTrigger className="mt-1.5">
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
                </div>
              </div>
            )}

            {/* Agendamento */}
            {activeTab === "schedule" && (
              <div className="space-y-6">
                <div className="bg-gradient-to-br from-purple-50 to-pink-50 dark:from-purple-950/30 dark:to-pink-950/30 rounded-xl p-6 border border-purple-200 dark:border-purple-800">
                  <h3 className="text-lg font-semibold mb-4 flex items-center gap-2">
                    <Clock className="h-5 w-5 text-purple-600 dark:text-purple-400" />
                    Configurações de Envio
                  </h3>
                  
                  <div className="space-y-4">
                    <div className="grid grid-cols-2 gap-4">
                      <div>
                        <Label htmlFor="startDate" className="text-sm font-medium">Data de Início</Label>
                        <Popover>
                          <PopoverTrigger asChild>
                            <Button variant="outline" className="w-full justify-start mt-1.5">
                              <CalendarIcon className="mr-2 h-4 w-4" />
                              {formData.startDate ? format(formData.startDate, "dd/MM/yyyy", { locale: ptBR }) : "Selecione"}
                            </Button>
                          </PopoverTrigger>
                          <PopoverContent className="w-auto p-0">
                            <Calendar
                              mode="single"
                              selected={formData.startDate || undefined}
                              onSelect={(date) => setFormData({ ...formData, startDate: date || null })}
                              initialFocus
                            />
                          </PopoverContent>
                        </Popover>
                      </div>

                      <div>
                        <Label htmlFor="endDate" className="text-sm font-medium">Data de Término</Label>
                        <Popover>
                          <PopoverTrigger asChild>
                            <Button variant="outline" className="w-full justify-start mt-1.5">
                              <CalendarIcon className="mr-2 h-4 w-4" />
                              {formData.endDate ? format(formData.endDate, "dd/MM/yyyy", { locale: ptBR }) : "Selecione"}
                            </Button>
                          </PopoverTrigger>
                          <PopoverContent className="w-auto p-0">
                            <Calendar
                              mode="single"
                              selected={formData.endDate || undefined}
                              onSelect={(date) => setFormData({ ...formData, endDate: date || null })}
                              initialFocus
                            />
                          </PopoverContent>
                        </Popover>
                      </div>
                    </div>

                    <div className="bg-white dark:bg-slate-800 rounded-lg p-4 border border-slate-200 dark:border-slate-700">
                      <Label htmlFor="maxDailySends" className="text-sm font-medium mb-3 block">Envios Diários Máximos</Label>
                      <Input
                        id="maxDailySends"
                        type="number"
                        value={formData.maxDailySends}
                        onChange={(e) => setFormData({ ...formData, maxDailySends: parseInt(e.target.value) || 100 })}
                        min={1}
                        max={10000}
                        className="mt-1"
                      />
                    </div>

                    <div className="bg-white dark:bg-slate-800 rounded-lg p-4 border border-slate-200 dark:border-slate-700">
                      <Label htmlFor="cooldownDaysPerCustomer" className="text-sm font-medium mb-3 block">Cooldown por Cliente (dias)</Label>
                      <Input
                        id="cooldownDaysPerCustomer"
                        type="number"
                        value={formData.cooldownDaysPerCustomer}
                        onChange={(e) => setFormData({ ...formData, cooldownDaysPerCustomer: parseInt(e.target.value) || 30 })}
                        min={0}
                        max={365}
                        className="mt-1"
                      />
                    </div>

                    <div className="flex items-center space-x-2 bg-white dark:bg-slate-800 rounded-lg p-4 border border-slate-200 dark:border-slate-700">
                      <Checkbox
                        id="requiresHumanApproval"
                        checked={formData.requiresHumanApproval}
                        onCheckedChange={(checked: boolean) => setFormData({ ...formData, requiresHumanApproval: checked })}
                      />
                      <Label htmlFor="requiresHumanApproval" className="text-sm font-medium">Requer Aprovação Manual</Label>
                    </div>

                    <div className="bg-white dark:bg-slate-800 rounded-lg p-4 border border-slate-200 dark:border-slate-700">
                      <Label className="text-sm font-medium mb-3 block">Horário Silencioso</Label>
                      <div className="grid grid-cols-2 gap-4">
                        <div>
                          <Label htmlFor="quietHourStart" className="text-xs text-muted-foreground">Início (hora)</Label>
                          <Input
                            id="quietHourStart"
                            type="number"
                            value={formData.quietHourStart}
                            onChange={(e) => setFormData({ ...formData, quietHourStart: parseInt(e.target.value) || 9 })}
                            min={0}
                            max={23}
                            className="mt-1"
                          />
                        </div>
                        <div>
                          <Label htmlFor="quietHourEnd" className="text-xs text-muted-foreground">Término (hora)</Label>
                          <Input
                            id="quietHourEnd"
                            type="number"
                            value={formData.quietHourEnd}
                            onChange={(e) => setFormData({ ...formData, quietHourEnd: parseInt(e.target.value) || 18 })}
                            min={0}
                            max={23}
                            className="mt-1"
                          />
                        </div>
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            )}

            {/* Mensagem */}
            {activeTab === "message" && (
              <div className="space-y-6">
                <div className="bg-gradient-to-br from-orange-50 to-amber-50 dark:from-orange-950/30 dark:to-amber-950/30 rounded-xl p-6 border border-orange-200 dark:border-orange-800">
                  <h3 className="text-lg font-semibold mb-4 flex items-center gap-2">
                    <MessageSquare className="h-5 w-5 text-orange-600 dark:text-orange-400" />
                    Configuração da Mensagem
                  </h3>
                  
                  <div className="space-y-4">
                    <div>
                      <Label htmlFor="messageTemplate" className="text-sm font-medium">Template da Mensagem *</Label>
                      <Textarea
                        id="messageTemplate"
                        value={formData.messageTemplate}
                        onChange={(e) => setFormData({ ...formData, messageTemplate: e.target.value })}
                        placeholder="Use {name} para o nome do cliente e {lifetime_value} para o valor de vida..."
                        rows={6}
                        required
                        className="mt-1.5"
                      />
                      <div className="flex items-center gap-2 mt-2">
                        <span className="text-xs text-muted-foreground">Variáveis disponíveis:</span>
                        <span className="text-xs font-mono bg-slate-100 dark:bg-slate-800 px-2 py-1 rounded">{"{name}"}</span>
                        <span className="text-xs font-mono bg-slate-100 dark:bg-slate-800 px-2 py-1 rounded">{"{lifetime_value}"}</span>
                      </div>
                    </div>

                    <div className="flex items-center space-x-2 bg-white dark:bg-slate-800 rounded-lg p-4 border border-slate-200 dark:border-slate-700">
                      <Checkbox
                        id="useNbaMessage"
                        checked={formData.useNbaMessage}
                        onCheckedChange={(checked: boolean) => setFormData({ ...formData, useNbaMessage: checked })}
                      />
                      <Label htmlFor="useNbaMessage" className="text-sm font-medium">Usar Mensagem Gerada por IA (NBA)</Label>
                    </div>

                    {/* Preview */}
                    {formData.messageTemplate && (
                      <div className="bg-white dark:bg-slate-800 rounded-lg p-4 border border-slate-200 dark:border-slate-700">
                        <Label className="text-sm font-medium mb-2 block">Preview da Mensagem</Label>
                        <div className="bg-slate-50 dark:bg-slate-900 rounded-lg p-4 text-sm">
                          {formData.messageTemplate
                            .replace("{name}", "João Silva")
                            .replace("{lifetime_value}", "R$ 5.000,00")}
                        </div>
                      </div>
                    )}
                  </div>
                </div>
              </div>
            )}

            {/* Ações */}
            <div className="flex justify-between items-center pt-4 border-t border-slate-200 dark:border-slate-700">
              <div className="flex gap-2">
                {activeTab !== "basic" && (
                  <Button
                    variant="outline"
                    onClick={() => setActiveTab("basic")}
                  >
                    Anterior
                  </Button>
                )}
                {activeTab !== "message" && (
                  <Button
                    onClick={() => {
                      const tabs = ["basic", "segmentation", "schedule", "message"];
                      const currentIndex = tabs.indexOf(activeTab);
                      if (currentIndex < tabs.length - 1) {
                        setActiveTab(tabs[currentIndex + 1]);
                      }
                    }}
                  >
                    Próximo
                  </Button>
                )}
              </div>
              <div className="flex gap-2">
                <Button variant="outline" onClick={onClose}>
                  Cancelar
                </Button>
                <Button onClick={handleSubmit} disabled={isSubmitting}>
                  {isSubmitting ? "Criando..." : "Criar Campanha"}
                </Button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>,
    portalContainer
  );
}
