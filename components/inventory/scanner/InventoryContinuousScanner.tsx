"use client";

import React, { useState } from "react";
import { useInventoryScanner, ScannedItemRecord } from "./InventoryScannerContext";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Label } from "@/components/ui/label";
import { 
  ScanLine, 
  Volume2, 
  VolumeX, 
  Edit3, 
  CheckCircle2, 
  AlertCircle, 
  ArrowLeft, 
  RefreshCw,
  SlidersHorizontal,
  PackageCheck,
  Hash,
  Sparkles
} from "lucide-react";
import { useRouter } from "next/navigation";
import { cn } from "@/lib/utils";

export function InventoryContinuousScanner() {
  const router = useRouter();
  const {
    inventoryNumber,
    inputRef,
    scanInput,
    setScanInput,
    terminatorMode,
    setTerminatorMode,
    audioFeedbackEnabled,
    setAudioFeedbackEnabled,
    isProcessing,
    scannedItems,
    lastScannedItem,
    totalUnitsCounted,
    totalUniqueProducts,
    unrecognizedCount,
    lastErrorMessage,
    handleManualSubmit,
    handleCorrectQuantity,
    refocus
  } = useInventoryScanner();

  // Correction Dialog state
  const [selectedItemForCorrection, setSelectedItemForCorrection] = useState<ScannedItemRecord | null>(null);
  const [correctionQty, setCorrectionQty] = useState<string>("");
  const [correctionReason, setCorrectionReason] = useState<string>("");
  const [isSubmittingCorrection, setIsSubmittingCorrection] = useState(false);

  const openCorrectionDialog = (item: ScannedItemRecord) => {
    setSelectedItemForCorrection(item);
    setCorrectionQty(item.totalCountedQuantity.toString());
    setCorrectionReason("Ajuste de conferência física");
  };

  const handleConfirmCorrection = async () => {
    if (!selectedItemForCorrection) return;
    const qty = parseFloat(correctionQty);
    if (isNaN(qty) || qty < 0) return;

    setIsSubmittingCorrection(true);
    const ok = await handleCorrectQuantity(selectedItemForCorrection, qty, correctionReason);
    setIsSubmittingCorrection(false);
    if (ok) {
      setSelectedItemForCorrection(null);
    }
  };

  const handleKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "Enter" && (terminatorMode === "ENTER" || terminatorMode === "BOTH")) {
      e.preventDefault();
      const code = (e.currentTarget as HTMLInputElement).value;
      handleManualSubmit(undefined, code);
    } else if (e.key === "Tab" && (terminatorMode === "TAB" || terminatorMode === "BOTH")) {
      e.preventDefault();
      const code = (e.currentTarget as HTMLInputElement).value;
      handleManualSubmit(undefined, code);
    }
  };

  return (
    <div className="flex flex-col min-h-screen bg-zinc-950 text-zinc-100 font-sans selection:bg-emerald-500/30">
      {/* Top Header */}
      <header className="flex items-center justify-between px-4 py-3 bg-zinc-900/90 border-b border-zinc-800 backdrop-blur sticky top-0 z-20">
        <div className="flex items-center gap-3">
          <Button
            variant="ghost"
            size="icon"
            onClick={() => router.push("/estoque/inventario")}
            className="text-zinc-400 hover:text-white hover:bg-zinc-800 rounded-xl"
            data-testid="btn-back-inventory"
          >
            <ArrowLeft className="w-5 h-5" />
          </Button>
          <div>
            <div className="flex items-center gap-2">
              <span className="text-xs font-mono font-bold uppercase tracking-wider text-emerald-400 bg-emerald-500/10 px-2 py-0.5 rounded-full border border-emerald-500/20">
                Contagem Contínua
              </span>
              <span className="text-xs text-zinc-400 font-mono" data-testid="inventory-number">
                {inventoryNumber}
              </span>
            </div>
            <h1 className="text-sm font-semibold text-zinc-200 mt-0.5">
              Inventário Físico com Leitor USB/Bluetooth
            </h1>
          </div>
        </div>

        {/* Action Toggles */}
        <div className="flex items-center gap-2">
          {/* Audio Feedback Toggle */}
          <Button
            variant="outline"
            size="sm"
            onClick={() => setAudioFeedbackEnabled(!audioFeedbackEnabled)}
            className={cn(
              "h-8 px-2.5 rounded-xl border-zinc-700 text-xs font-medium gap-1.5",
              audioFeedbackEnabled ? "bg-zinc-800 text-zinc-200" : "bg-zinc-900/50 text-zinc-500 line-through"
            )}
            title={audioFeedbackEnabled ? "Som ativado" : "Som desativado"}
            data-testid="btn-toggle-sound"
          >
            {audioFeedbackEnabled ? <Volume2 className="w-3.5 h-3.5 text-emerald-400" /> : <VolumeX className="w-3.5 h-3.5" />}
            <span className="hidden sm:inline">{audioFeedbackEnabled ? "Som Ativo" : "Mudo"}</span>
          </Button>

          {/* Terminator Switcher */}
          <Button
            variant="outline"
            size="sm"
            onClick={() => {
              const next: Record<string, "ENTER" | "TAB" | "BOTH"> = { ENTER: "TAB", TAB: "BOTH", BOTH: "ENTER" };
              setTerminatorMode(next[terminatorMode]);
            }}
            className="h-8 px-2.5 rounded-xl border-zinc-700 bg-zinc-800 text-zinc-300 text-xs font-mono"
            title="Alternar tecla terminadora do scanner (Enter / Tab / Ambos)"
            data-testid="btn-terminator-mode"
          >
            <SlidersHorizontal className="w-3.5 h-3.5 mr-1 text-zinc-400" />
            Term: {terminatorMode}
          </Button>
        </div>
      </header>

      {/* Main Content Area */}
      <main className="flex-1 flex flex-col max-w-5xl w-full mx-auto p-4 sm:p-6 space-y-6">
        {/* KPI Summary Banner */}
        <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
          <Card className="bg-zinc-900/80 border-zinc-800 shadow-md">
            <CardContent className="p-3.5 flex items-center justify-between">
              <div>
                <p className="text-[11px] font-medium text-zinc-400 uppercase tracking-wider">Peças Lidas</p>
                <p className="text-2xl font-bold font-mono text-emerald-400 mt-0.5" data-testid="kpi-total-units">
                  {totalUnitsCounted}
                </p>
              </div>
              <div className="w-10 h-10 rounded-xl bg-emerald-500/10 flex items-center justify-center text-emerald-400 border border-emerald-500/20">
                <PackageCheck className="w-5 h-5" />
              </div>
            </CardContent>
          </Card>

          <Card className="bg-zinc-900/80 border-zinc-800 shadow-md">
            <CardContent className="p-3.5 flex items-center justify-between">
              <div>
                <p className="text-[11px] font-medium text-zinc-400 uppercase tracking-wider">Produtos Únicos</p>
                <p className="text-2xl font-bold font-mono text-zinc-200 mt-0.5" data-testid="kpi-unique-products">
                  {totalUniqueProducts}
                </p>
              </div>
              <div className="w-10 h-10 rounded-xl bg-zinc-800 flex items-center justify-center text-zinc-400">
                <Hash className="w-5 h-5" />
              </div>
            </CardContent>
          </Card>

          <Card className="bg-zinc-900/80 border-zinc-800 shadow-md">
            <CardContent className="p-3.5 flex items-center justify-between">
              <div>
                <p className="text-[11px] font-medium text-zinc-400 uppercase tracking-wider">Não Reconhecidos</p>
                <p className={cn("text-2xl font-bold font-mono mt-0.5", unrecognizedCount > 0 ? "text-amber-400" : "text-zinc-500")} data-testid="kpi-unrecognized">
                  {unrecognizedCount}
                </p>
              </div>
              <div className="w-10 h-10 rounded-xl bg-amber-500/10 flex items-center justify-center text-amber-400 border border-amber-500/20">
                <AlertCircle className="w-5 h-5" />
              </div>
            </CardContent>
          </Card>

          <Card className="bg-zinc-900/80 border-zinc-800 shadow-md">
            <CardContent className="p-3.5 flex items-center justify-between">
              <div>
                <p className="text-[11px] font-medium text-zinc-400 uppercase tracking-wider">Status Motor</p>
                <p className="text-xs font-semibold text-emerald-400 mt-1.5 flex items-center gap-1.5">
                  <span className="relative flex h-2 w-2">
                    <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-emerald-400 opacity-75"></span>
                    <span className="relative inline-flex rounded-full h-2 w-2 bg-emerald-500"></span>
                  </span>
                  Kardex V3 Ativo
                </p>
              </div>
              <Button
                variant="ghost"
                size="icon"
                onClick={refocus}
                className="w-10 h-10 rounded-xl bg-zinc-800 text-zinc-400 hover:text-white"
                title="Recuperar foco no scanner"
              >
                <RefreshCw className="w-4 h-4" />
              </Button>
            </CardContent>
          </Card>
        </div>

        {/* Central Scanner Input Box */}
        <Card className="bg-zinc-900 border-zinc-800 shadow-xl overflow-hidden relative">
          <div className="absolute top-0 left-0 right-0 h-1 bg-gradient-to-r from-emerald-500 via-teal-500 to-cyan-500" />
          <CardContent className="p-5 sm:p-7 text-center space-y-4">
            <div className="flex items-center justify-center gap-2 text-zinc-400 text-xs font-medium uppercase tracking-wider">
              <ScanLine className="w-4 h-4 text-emerald-400 animate-pulse" />
              Leitura Contínua via Emulador de Teclado
            </div>

            <form onSubmit={handleManualSubmit} className="max-w-xl mx-auto space-y-2">
              <div className="relative">
                <Input
                  ref={inputRef}
                  value={scanInput}
                  onChange={(e) => setScanInput(e.target.value)}
                  onKeyDown={handleKeyDown}
                  placeholder="Bipe com o leitor ou digite o código..."
                  className="bg-black/80 border-zinc-700 text-center font-mono text-xl sm:text-2xl h-14 rounded-2xl focus-visible:ring-emerald-500 focus-visible:border-emerald-500 tracking-wider text-emerald-400 placeholder:text-zinc-600 shadow-inner"
                  disabled={isProcessing}
                  autoComplete="off"
                  data-testid="input-barcode-scanner"
                />
                {isProcessing && (
                  <div className="absolute right-4 top-4 text-zinc-400 flex items-center gap-1.5 text-xs font-mono">
                    <RefreshCw className="w-4 h-4 animate-spin text-emerald-400" />
                    Gravando...
                  </div>
                )}
              </div>
              <p className="text-[11px] text-zinc-500">
                O foco permanece ativo automaticamente após cada leitura. Pressione Enter ou Tab para confirmar.
              </p>
            </form>

            {/* Error Banner if last read failed */}
            {lastErrorMessage && (
              <div className="p-3 rounded-xl bg-rose-500/10 border border-rose-500/20 text-rose-400 text-xs font-medium flex items-center justify-center gap-2 max-w-xl mx-auto" data-testid="scanner-error-banner">
                <AlertCircle className="w-4 h-4 shrink-0" />
                {lastErrorMessage}
              </div>
            )}
          </CardContent>
        </Card>

        {/* Last Read Product Card */}
        {lastScannedItem && (
          <Card className="bg-zinc-900/90 border-emerald-500/30 shadow-lg" data-testid="last-scanned-card">
            <CardContent className="p-4 sm:p-5 flex flex-col sm:flex-row sm:items-center justify-between gap-4">
              <div className="flex items-start gap-3.5">
                <div className="w-12 h-12 rounded-2xl bg-emerald-500/10 border border-emerald-500/20 flex items-center justify-center text-emerald-400 shrink-0 mt-0.5">
                  <CheckCircle2 className="w-6 h-6" />
                </div>
                <div>
                  <div className="flex items-center gap-2">
                    <span className="text-[10px] uppercase font-bold tracking-wider px-2 py-0.5 rounded-full bg-emerald-500/20 text-emerald-300 font-mono">
                      Último Bip Confirmado
                    </span>
                    {lastScannedItem.brandName && (
                      <span className="text-xs font-semibold text-zinc-400">
                        {lastScannedItem.brandName}
                      </span>
                    )}
                  </div>
                  <h3 className="text-base font-bold text-zinc-100 mt-1">
                    {lastScannedItem.productName || lastScannedItem.sku}
                  </h3>
                  <div className="flex flex-wrap items-center gap-3 text-xs text-zinc-400 font-mono mt-1">
                    <span>SKU: {lastScannedItem.sku}</span>
                    {lastScannedItem.barcode && <span>EAN: {lastScannedItem.barcode}</span>}
                    {lastScannedItem.modelName && <span>Mod: {lastScannedItem.modelName}</span>}
                    {lastScannedItem.color && <span>Cor: {lastScannedItem.color}</span>}
                  </div>
                </div>
              </div>

              {/* Quantity badge & quick edit */}
              <div className="flex items-center gap-3 self-end sm:self-center">
                <div className="text-right">
                  <span className="text-[10px] text-zinc-400 uppercase tracking-wider block">Total do Item</span>
                  <span className="text-2xl font-black font-mono text-emerald-400" data-testid="last-item-total">
                    {lastScannedItem.totalCountedQuantity}
                  </span>
                </div>
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() => openCorrectionDialog(lastScannedItem)}
                  className="rounded-xl border-zinc-700 bg-zinc-800 hover:bg-zinc-700 text-zinc-200 text-xs gap-1.5 h-9"
                  data-testid="btn-correct-last-item"
                >
                  <Edit3 className="w-3.5 h-3.5" />
                  Corrigir
                </Button>
              </div>
            </CardContent>
          </Card>
        )}

        {/* Recent Scan Audit Trail */}
        <div className="space-y-3">
          <div className="flex items-center justify-between">
            <h2 className="text-xs font-bold uppercase tracking-wider text-zinc-400 flex items-center gap-2">
              <Sparkles className="w-3.5 h-3.5 text-zinc-500" />
              Trilha Recente de Leituras ({scannedItems.length})
            </h2>
            <span className="text-[11px] text-zinc-500">Ordenado por horário decrescente</span>
          </div>

          <div className="space-y-2 pb-12">
            {scannedItems.length === 0 ? (
              <div className="text-center py-12 rounded-2xl border border-dashed border-zinc-800 text-zinc-600 text-sm flex flex-col items-center">
                <ScanLine className="w-10 h-10 mb-2 opacity-20" />
                Nenhum código lido nesta sessão de inventário.
              </div>
            ) : (
              scannedItems.map((item, idx) => (
                <div
                  key={`${item.id}-${item.timestamp}-${idx}`}
                  className="flex items-center justify-between p-3.5 rounded-2xl bg-zinc-900/60 border border-zinc-800/80 hover:border-zinc-700 transition-colors"
                  data-testid="scanned-item-row"
                >
                  <div className="flex items-center gap-3">
                    <div className="w-8 h-8 rounded-xl bg-zinc-800 flex items-center justify-center text-xs font-mono font-bold text-zinc-400 shrink-0">
                      #{scannedItems.length - idx}
                    </div>
                    <div>
                      <div className="font-semibold text-sm text-zinc-200">
                        {item.productName || item.sku}
                      </div>
                      <div className="text-xs font-mono text-zinc-500 flex items-center gap-2">
                        <span>{item.barcode}</span>
                        {item.brandName && <span>• {item.brandName}</span>}
                        {item.color && <span>• {item.color}</span>}
                      </div>
                    </div>
                  </div>

                  <div className="flex items-center gap-4">
                    <div className="text-right">
                      <span className="text-xs font-bold font-mono text-emerald-400 block">
                        +{item.scannedQuantity}
                      </span>
                      <span className="text-[10px] text-zinc-500 font-mono">
                        Total: {item.totalCountedQuantity}
                      </span>
                    </div>

                    <Button
                      variant="ghost"
                      size="icon"
                      onClick={() => openCorrectionDialog(item)}
                      className="w-8 h-8 rounded-lg text-zinc-400 hover:text-white hover:bg-zinc-800"
                      title="Corrigir quantidade do produto"
                    >
                      <Edit3 className="w-3.5 h-3.5" />
                    </Button>
                  </div>
                </div>
              ))
            )}
          </div>
        </div>
      </main>

      {/* Manual Quantity Correction Dialog */}
      <Dialog open={!!selectedItemForCorrection} onOpenChange={(open) => !open && setSelectedItemForCorrection(null)}>
        <DialogContent className="bg-zinc-900 border-zinc-800 text-zinc-100 max-w-md">
          <DialogHeader>
            <DialogTitle className="text-base font-bold text-zinc-100">
              Corrigir Quantidade Contada
            </DialogTitle>
            <DialogDescription className="text-xs text-zinc-400">
              Esta ação registra uma contagem retificada com auditoria sem alterar prematuramente o saldo físico no Kardex.
            </DialogDescription>
          </DialogHeader>

          {selectedItemForCorrection && (
            <div className="space-y-4 py-2">
              <div className="p-3 rounded-xl bg-zinc-950 border border-zinc-800">
                <p className="text-xs font-bold text-zinc-200">
                  {selectedItemForCorrection.productName || selectedItemForCorrection.sku}
                </p>
                <p className="text-[11px] font-mono text-zinc-400 mt-0.5">
                  SKU: {selectedItemForCorrection.sku} | Código: {selectedItemForCorrection.barcode}
                </p>
                <p className="text-xs text-emerald-400 font-mono mt-1">
                  Quantidade atual registrada: <b>{selectedItemForCorrection.totalCountedQuantity}</b>
                </p>
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="correction-qty" className="text-xs text-zinc-300">
                  Nova Quantidade Físicamente Contada
                </Label>
                <Input
                  id="correction-qty"
                  type="number"
                  min="0"
                  step="1"
                  value={correctionQty}
                  onChange={(e) => setCorrectionQty(e.target.value)}
                  className="bg-black border-zinc-700 text-zinc-100 font-mono text-lg"
                  data-testid="input-correction-qty"
                />
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="correction-reason" className="text-xs text-zinc-300">
                  Motivo da Retificação
                </Label>
                <Input
                  id="correction-reason"
                  value={correctionReason}
                  onChange={(e) => setCorrectionReason(e.target.value)}
                  placeholder="Ex: Leitura duplicada por bip acidental"
                  className="bg-black border-zinc-700 text-zinc-100 text-sm"
                  data-testid="input-correction-reason"
                />
              </div>
            </div>
          )}

          <DialogFooter className="gap-2 sm:gap-0">
            <Button
              variant="ghost"
              onClick={() => setSelectedItemForCorrection(null)}
              className="text-zinc-400 hover:text-white"
            >
              Cancelar
            </Button>
            <Button
              onClick={handleConfirmCorrection}
              disabled={isSubmittingCorrection || !correctionQty}
              className="bg-emerald-600 hover:bg-emerald-500 text-white font-semibold rounded-xl"
              data-testid="btn-confirm-correction"
            >
              {isSubmittingCorrection ? "Salvando..." : "Salvar Retificação"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
