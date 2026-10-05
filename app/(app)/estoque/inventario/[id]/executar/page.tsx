"use client";

import { useState, useEffect, useRef } from "react";
import { useParams, useRouter } from "next/navigation";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Card, CardContent } from "@/components/ui/card";
import { ArrowLeft, Check, ScanLine, X, AlertTriangle } from "lucide-react";
import { cn } from "@/lib/utils";

// Minimal layout for the scanner
export default function InventoryScannerPage() {
  const { id } = useParams() as { id: string };
  const router = useRouter();
  const [loading, setLoading] = useState(false);
  const [scanInput, setScanInput] = useState("");
  const inputRef = useRef<HTMLInputElement>(null);
  
  // Scanned items in current session
  const [scannedItems, setScannedItems] = useState<{ sku: string; qty: number; timestamp: number }[]>([]);
  
  // Keep focus on input for USB scanner
  useEffect(() => {
    const focusInput = () => {
      if (document.activeElement?.tagName !== "INPUT") {
        inputRef.current?.focus();
      }
    };
    
    document.addEventListener("click", focusInput);
    focusInput();
    
    return () => document.removeEventListener("click", focusInput);
  }, []);

  const handleScan = async (e: React.FormEvent) => {
    e.preventDefault();
    const barcode = scanInput.trim();
    if (!barcode) return;
    
    setLoading(true);
    
    // In a real app, we would search for the barcode in local state or via API
    // If found, we submit the count.
    
    // Simulation:
    setTimeout(async () => {
      try {
        // Assume barcode is the productId for now, or we lookup. 
        // Sending 1 unit per scan.
        const res = await fetch(`/api/stock-inventories/${id}/counts`, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({
            productId: "00000000-0000-0000-0000-000000000000", // Would be mapped from barcode
            productVariantId: null,
            countedQuantity: 1, // Auto-increment by 1 for barcode scans
            isUnexpectedItem: false
          })
        });
        
        if (!res.ok) throw new Error("Falha ao registrar");
        
        setScannedItems(prev => [{ sku: barcode, qty: 1, timestamp: Date.now() }, ...prev]);
        toast.success(`Scaneado: ${barcode}`);
      } catch (err) {
        toast.error("Produto não reconhecido ou erro na gravação.");
      } finally {
        setScanInput("");
        setLoading(false);
        inputRef.current?.focus();
      }
    }, 300);
  };

  const removeLastScan = () => {
    // Logical deletion logic would go here.
    if (scannedItems.length === 0) return;
    toast("Funcionalidade de desfazer em desenvolvimento.");
  };

  return (
    <div className="flex flex-col min-h-screen bg-black text-white">
      {/* Header Mobile */}
      <header className="flex items-center justify-between p-4 bg-zinc-900 border-b border-zinc-800 shrink-0">
        <Button variant="ghost" size="icon" onClick={() => router.push("/estoque/inventario")} className="text-zinc-400 hover:text-white hover:bg-zinc-800">
          <ArrowLeft className="w-5 h-5" />
        </Button>
        <div className="text-center">
          <h1 className="text-sm font-bold leading-none">Contagem Cega</h1>
          <span className="text-[10px] text-zinc-500 font-mono">INV-XXXX</span>
        </div>
        <div className="w-9" /> {/* Spacer */}
      </header>

      {/* Main Scanner Area */}
      <main className="flex-1 flex flex-col p-4">
        <Card className="bg-zinc-900 border-zinc-800 mb-6 shrink-0 shadow-2xl">
          <CardContent className="p-4 sm:p-6 text-center space-y-4">
            <div className="mx-auto w-16 h-16 rounded-full bg-emerald-500/10 flex items-center justify-center animate-pulse">
              <ScanLine className="w-8 h-8 text-emerald-500" />
            </div>
            
            <div>
              <h2 className="font-semibold text-zinc-200">Pronto para Bipar</h2>
              <p className="text-xs text-zinc-500 mt-1">Conecte o leitor USB/Bluetooth e leia o código.</p>
            </div>

            <form onSubmit={handleScan}>
              <Input
                ref={inputRef}
                value={scanInput}
                onChange={(e) => setScanInput(e.target.value)}
                placeholder="Ex: 7891000..."
                className="bg-black border-zinc-800 text-center font-mono text-lg h-12 focus-visible:ring-emerald-500"
                disabled={loading}
                autoComplete="off"
              />
            </form>
          </CardContent>
        </Card>

        {/* History List */}
        <div className="flex-1 flex flex-col">
          <div className="flex items-center justify-between mb-3">
            <h3 className="text-xs font-bold uppercase tracking-wider text-zinc-500">Últimos Lidos</h3>
            <span className="text-xs font-mono bg-zinc-800 px-2 py-0.5 rounded text-zinc-300">
              Sessão: {scannedItems.length}
            </span>
          </div>

          <div className="space-y-2 overflow-y-auto pb-20">
            {scannedItems.length === 0 ? (
              <div className="text-center py-10 text-zinc-600 text-sm flex flex-col items-center">
                <ScanLine className="w-8 h-8 mb-2 opacity-20" />
                Nenhum item lido ainda.
              </div>
            ) : (
              scannedItems.map((item, idx) => (
                <div key={item.timestamp} className="flex items-center justify-between p-3 rounded-xl bg-zinc-900 border border-zinc-800/50">
                  <div className="flex items-center gap-3">
                    <div className="w-8 h-8 rounded-full bg-emerald-500/10 flex items-center justify-center shrink-0">
                      <Check className="w-4 h-4 text-emerald-500" />
                    </div>
                    <div>
                      <div className="font-mono text-sm font-bold text-zinc-200">{item.sku}</div>
                      <div className="text-[10px] text-zinc-500">Há {Math.floor((Date.now() - item.timestamp) / 1000)}s</div>
                    </div>
                  </div>
                  <div className="text-right">
                    <div className="font-bold text-emerald-400">+{item.qty}</div>
                  </div>
                </div>
              ))
            )}
          </div>
        </div>
      </main>

      {/* Floating Action Bar */}
      <div className="fixed bottom-0 left-0 right-0 p-4 bg-gradient-to-t from-black via-black to-transparent">
        <Button 
          variant="destructive" 
          className="w-full h-12 rounded-full font-bold shadow-lg shadow-rose-900/20"
          onClick={removeLastScan}
          disabled={scannedItems.length === 0}
        >
          <AlertTriangle className="w-4 h-4 mr-2" />
          Desfazer Último Leitura
        </Button>
      </div>
    </div>
  );
}
