"use client";

import React, { createContext, useContext, useState, useEffect, useCallback, useRef } from "react";
import { toast } from "sonner";

export interface ScannedItemRecord {
  id: string;
  sku: string;
  barcode: string;
  productName: string;
  brandName?: string;
  modelName?: string;
  color?: string;
  scannedQuantity: number;
  totalCountedQuantity: number;
  timestamp: number;
  isUnexpected?: boolean;
}

export type TerminatorMode = "ENTER" | "TAB" | "BOTH";

interface InventoryScannerContextType {
  inventoryId: string;
  inventoryNumber: string;
  status: string;
  inputRef: React.RefObject<HTMLInputElement | null>;
  scanInput: string;
  setScanInput: (val: string) => void;
  terminatorMode: TerminatorMode;
  setTerminatorMode: (mode: TerminatorMode) => void;
  audioFeedbackEnabled: boolean;
  setAudioFeedbackEnabled: (enabled: boolean) => void;
  isProcessing: boolean;
  scannedItems: ScannedItemRecord[];
  lastScannedItem: ScannedItemRecord | null;
  totalUnitsCounted: number;
  totalUniqueProducts: number;
  unrecognizedCount: number;
  lastErrorMessage: string | null;
  handleManualSubmit: (e?: React.FormEvent, overrideCode?: string) => Promise<void>;
  handleCorrectQuantity: (targetItem: ScannedItemRecord, newQuantity: number, reason: string) => Promise<boolean>;
  refocus: () => void;
}

const InventoryScannerContext = createContext<InventoryScannerContextType | null>(null);

// Audio Synthesis using Web Audio API (Zero external assets, 100% reliable)
class ScannerAudioFeedback {
  private ctx: AudioContext | null = null;

  private getContext(): AudioContext | null {
    if (typeof window === "undefined") return null;
    if (!this.ctx) {
      const AudioCtx = window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
      if (AudioCtx) this.ctx = new AudioCtx();
    }
    if (this.ctx && this.ctx.state === "suspended") {
      this.ctx.resume();
    }
    return this.ctx;
  }

  playSuccess() {
    try {
      const ctx = this.getContext();
      if (!ctx) return;
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();
      osc.type = "sine";
      osc.frequency.setValueAtTime(1200, ctx.currentTime);
      osc.frequency.exponentialRampToValueAtTime(1800, ctx.currentTime + 0.08);
      gain.gain.setValueAtTime(0.15, ctx.currentTime);
      gain.gain.exponentialRampToValueAtTime(0.01, ctx.currentTime + 0.08);
      osc.connect(gain);
      gain.connect(ctx.destination);
      osc.start();
      osc.stop(ctx.currentTime + 0.08);
    } catch {
      // Audio autoplay policy fallback
    }
  }

  playNotFound() {
    try {
      const ctx = this.getContext();
      if (!ctx) return;
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();
      osc.type = "sawtooth";
      osc.frequency.setValueAtTime(320, ctx.currentTime);
      osc.frequency.linearRampToValueAtTime(220, ctx.currentTime + 0.15);
      gain.gain.setValueAtTime(0.2, ctx.currentTime);
      gain.gain.exponentialRampToValueAtTime(0.01, ctx.currentTime + 0.15);
      osc.connect(gain);
      gain.connect(ctx.destination);
      osc.start();
      osc.stop(ctx.currentTime + 0.15);
    } catch {
      // Audio autoplay policy fallback
    }
  }

  playError() {
    try {
      const ctx = this.getContext();
      if (!ctx) return;
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();
      osc.type = "square";
      osc.frequency.setValueAtTime(180, ctx.currentTime);
      gain.gain.setValueAtTime(0.2, ctx.currentTime);
      gain.gain.exponentialRampToValueAtTime(0.01, ctx.currentTime + 0.25);
      osc.connect(gain);
      gain.connect(ctx.destination);
      osc.start();
      osc.stop(ctx.currentTime + 0.25);
    } catch {
      // Audio autoplay policy fallback
    }
  }
}

const soundManager = new ScannerAudioFeedback();

export function InventoryScannerProvider({
  inventoryId,
  inventoryNumber = "INV-2026",
  initialStatus = "COUNTING",
  children,
}: {
  inventoryId: string;
  inventoryNumber?: string;
  initialStatus?: string;
  children: React.ReactNode;
}) {
  const inputRef = useRef<HTMLInputElement | null>(null);
  const [scanInput, setScanInput] = useState("");
  const [terminatorMode, setTerminatorMode] = useState<TerminatorMode>("ENTER");
  const [audioFeedbackEnabled, setAudioFeedbackEnabled] = useState(true);
  const [isProcessing, setIsProcessing] = useState(false);
  const [scannedItems, setScannedItems] = useState<ScannedItemRecord[]>([]);
  const [unrecognizedCount, setUnrecognizedCount] = useState(0);
  const [lastErrorMessage, setLastErrorMessage] = useState<string | null>(null);

  const refocus = useCallback(() => {
    if (inputRef.current) {
      inputRef.current.focus();
    }
  }, []);

  // Maintain continuous focus without interrupting other user inputs or modals
  useEffect(() => {
    const keepFocus = (e: MouseEvent) => {
      const target = e.target as HTMLElement | null;
      if (
        target?.tagName !== "INPUT" &&
        target?.tagName !== "TEXTAREA" &&
        target?.tagName !== "BUTTON" &&
        !target?.closest("[role='dialog']")
      ) {
        refocus();
      }
    };

    document.addEventListener("click", keepFocus);
    refocus();
    return () => document.removeEventListener("click", keepFocus);
  }, [refocus]);

  // Load execution snapshot on mount
  useEffect(() => {
    async function loadSnapshot() {
      try {
        const res = await fetch(`/api/stock-inventories/${inventoryId}/execute`);
        if (!res.ok) return;
        const data = await res.json();
        if (data?.items && Array.isArray(data.items)) {
          // Initialize local state with items that already have counts recorded
          const existingCounted = data.items
            .filter((item: any) => typeof item.countedQuantity === "number" && item.countedQuantity > 0)
            .map((item: any) => ({
              id: item.itemId,
              sku: item.sku,
              barcode: item.barcode,
              productName: item.productName,
              brandName: undefined,
              modelName: undefined,
              color: undefined,
              scannedQuantity: item.countedQuantity,
              totalCountedQuantity: item.countedQuantity,
              timestamp: Date.now(),
              isUnexpected: false,
            }));

          if (existingCounted.length > 0) {
            setScannedItems(existingCounted);
          }
        }
      } catch {
        // Fallback or offline support
      }
    }
    loadSnapshot();
  }, [inventoryId]);

  const isProcessingRef = useRef(false);

  const processBarcodeScan = useCallback(
    async (codeToProcess: string) => {
      const barcode = codeToProcess.trim();
      if (!barcode || isProcessingRef.current) return;

      isProcessingRef.current = true;
      setIsProcessing(true);
      setLastErrorMessage(null);

      const opId = `OP-${Date.now()}-${Math.floor(Math.random() * 1000)}`;

      try {
        const res = await fetch(`/api/stock-inventories/${inventoryId}/scan`, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({
            barcode,
            quantity: 1,
            operationId: opId,
          }),
        });

        const data = await res.json();

        if (!res.ok) {
          const msg = data?.message || "Código não encontrado ou não pertence a este escopo.";
          setLastErrorMessage(msg);
          setUnrecognizedCount((prev) => prev + 1);
          if (audioFeedbackEnabled) soundManager.playNotFound();
          toast.error(`Não reconhecido: ${barcode}`, {
            description: msg,
          });
          return;
        }

        // Successfully confirmed by backend and persisted
        if (audioFeedbackEnabled) soundManager.playSuccess();

        const newRecord: ScannedItemRecord = {
          id: data.inventoryItemId || `${data.productId}-${Date.now()}`,
          sku: data.sku,
          barcode: data.barcode,
          productName: data.productName,
          brandName: data.brandName,
          modelName: data.modelName,
          color: data.color,
          scannedQuantity: data.scannedQuantity,
          totalCountedQuantity: data.totalItemCountedQuantity,
          timestamp: Date.now(),
          isUnexpected: data.isUnexpectedItem,
        };

        setScannedItems((prev) => {
          // Update existing records for the same item with new total counted quantity
          const updated = prev.map((item) =>
            item.sku === data.sku
              ? { ...item, totalCountedQuantity: data.totalItemCountedQuantity }
              : item
          );
          return [newRecord, ...updated];
        });

        toast.success(`+1 ${data.productName || data.sku}`, {
          description: `Total contado do item: ${data.totalItemCountedQuantity}`,
        });
      } catch (err: unknown) {
        const errMessage = err instanceof Error ? err.message : "Falha de rede ou timeout.";
        setLastErrorMessage(errMessage);
        if (audioFeedbackEnabled) soundManager.playError();
        toast.error("Erro ao registrar bipagem", {
          description: errMessage,
        });
      } finally {
        setScanInput("");
        isProcessingRef.current = false;
        setIsProcessing(false);
        refocus();
      }
    },
    [inventoryId, audioFeedbackEnabled, refocus]
  );

  const handleManualSubmit = async (e?: React.FormEvent, overrideCode?: string) => {
    if (e) {
      e.preventDefault();
      e.stopPropagation();
    }
    const currentText = (overrideCode ?? scanInput).trim();
    if (currentText) {
      setScanInput("");
      await processBarcodeScan(currentText);
    }
  };

  const handleCorrectQuantity = async (
    targetItem: ScannedItemRecord,
    newQuantity: number,
    reason: string
  ): Promise<boolean> => {
    setIsProcessing(true);
    try {
      const res = await fetch(`/api/stock-inventories/${inventoryId}/correct`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          inventoryItemId: targetItem.id.includes("-") ? targetItem.id : undefined,
          barcode: targetItem.barcode || targetItem.sku,
          targetQuantity: newQuantity,
          reason,
        }),
      });

      const data = await res.json();
      if (!res.ok) {
        throw new Error(data?.message || "Erro ao corrigir quantidade.");
      }

      setScannedItems((prev) =>
        prev.map((item) =>
          item.sku === targetItem.sku || item.id === targetItem.id
            ? { ...item, totalCountedQuantity: newQuantity }
            : item
        )
      );

      if (audioFeedbackEnabled) soundManager.playSuccess();
      toast.success("Quantidade corrigida com sucesso!", {
        description: `${targetItem.productName}: Nova contagem = ${newQuantity}`,
      });
      return true;
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : "Erro desconhecido";
      if (audioFeedbackEnabled) soundManager.playError();
      toast.error("Erro na correção", { description: msg });
      return false;
    } finally {
      setIsProcessing(false);
      refocus();
    }
  };

  const totalUnitsCounted = scannedItems.reduce((acc, item) => acc + item.scannedQuantity, 0);
  const totalUniqueProducts = new Set(scannedItems.map((item) => item.sku)).size;
  const lastScannedItem = scannedItems[0] || null;

  return (
    <InventoryScannerContext.Provider
      value={{
        inventoryId,
        inventoryNumber,
        status: initialStatus,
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
        refocus,
      }}
    >
      {children}
    </InventoryScannerContext.Provider>
  );
}

export function useInventoryScanner() {
  const context = useContext(InventoryScannerContext);
  if (!context) {
    throw new Error("useInventoryScanner must be used within an InventoryScannerProvider");
  }
  return context;
}
