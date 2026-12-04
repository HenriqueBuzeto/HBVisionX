"use client";

import { useState } from "react";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogFooter } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { ReplenishmentItem, ApproveSuggestionInput, IgnoreSuggestionInput } from "@/hooks/useStockReplenishment";
import { toast } from "sonner";
import { ShoppingCart, ArrowRightLeft, AlertTriangle } from "lucide-react";

interface Props {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  item: ReplenishmentItem | null;
  onApprove: (input: ApproveSuggestionInput) => Promise<any>;
  onIgnore: (input: IgnoreSuggestionInput) => Promise<any>;
}

export function ReplenishmentActionModal({
  open,
  onOpenChange,
  item,
  onApprove,
  onIgnore,
}: Props) {
  const [actionType, setActionType] = useState<"BUY" | "TRANSFER">("BUY");
  const [quantity, setQuantity] = useState<number>(0);
  const [sourceBranchId, setSourceBranchId] = useState<string>("");
  const [notes, setNotes] = useState<string>("");
  const [ignoreReason, setIgnoreReason] = useState<string>("");
  const [isIgnoring, setIsIgnoring] = useState<boolean>(false);
  const [submitting, setSubmitting] = useState<boolean>(false);

  // Inicializa quando abre o modal
  const handleOpen = (newOpen: boolean) => {
    if (newOpen && item) {
      setActionType(item.suggestionType === "TRANSFER" ? "TRANSFER" : "BUY");
      setQuantity(item.suggestedQuantity || item.minimumStock || 1);
      
      const firstSameCompanyBranch = item.otherBranchesAvailability.find(b => b.isSameCompany && b.excessQuantity > 0);
      setSourceBranchId(firstSameCompanyBranch?.branchId || "");
      setNotes("");
      setIgnoreReason("");
      setIsIgnoring(false);
    }
    onOpenChange(newOpen);
  };

  const handleConfirm = async () => {
    if (!item) return;
    setSubmitting(true);
    try {
      if (isIgnoring) {
        if (!ignoreReason.trim()) {
          toast.error("O motivo para ignorar a sugestão é obrigatório.");
          return;
        }
        await onIgnore({
          branchId: item.branchId,
          productId: item.productId,
          reason: ignoreReason,
        });
        toast.success("Sugestão de reposição ignorada com sucesso.");
      } else {
        if (quantity <= 0) {
          toast.error("A quantidade deve ser maior que zero.");
          return;
        }
        if (actionType === "TRANSFER" && !sourceBranchId) {
          toast.error("Selecione a filial de origem para transferência.");
          return;
        }

        await onApprove({
          branchId: item.branchId,
          productId: item.productId,
          actionType,
          quantity,
          sourceBranchId: actionType === "TRANSFER" ? sourceBranchId : undefined,
          preferredSupplierId: item.preferredSupplierId,
          notes,
        });

        toast.success(
          actionType === "TRANSFER"
            ? "Solicitação de transferência gerada com sucesso!"
            : "Pedido de compra gerado em rascunho com sucesso!"
        );
      }
      onOpenChange(false);
    } catch (err: any) {
      toast.error(err.message || "Erro ao processar ação de reposição");
    } finally {
      setSubmitting(false);
    }
  };

  if (!item) return null;

  const validTransferBranches = item.otherBranchesAvailability.filter(b => b.isSameCompany);

  return (
    <Dialog open={open} onOpenChange={handleOpen}>
      <DialogContent className="sm:max-w-[550px] p-0 overflow-hidden bg-background">
        <DialogHeader className="px-6 py-4 border-b bg-muted/20">
          <DialogTitle className="text-lg font-semibold flex items-center gap-2">
            {isIgnoring ? (
              <>
                <AlertTriangle className="h-5 w-5 text-amber-500" />
                Ignorar Sugestão de Reposição
              </>
            ) : actionType === "TRANSFER" ? (
              <>
                <ArrowRightLeft className="h-5 w-5 text-blue-600" />
                Solicitar Transferência de Abastecimento
              </>
            ) : (
              <>
                <ShoppingCart className="h-5 w-5 text-emerald-600" />
                Gerar Pedido de Compra
              </>
            )}
          </DialogTitle>
          <p className="text-xs text-muted-foreground mt-1">
            {item.productName} ({item.productSku || "Sem SKU"}) — Filial: {item.branchName}
          </p>
        </DialogHeader>

        <div className="p-6 space-y-4">
          {!isIgnoring ? (
            <>
              <div className="space-y-1.5">
                <Label>Tipo de Ação</Label>
                <div className="grid grid-cols-2 gap-2">
                  <Button
                    type="button"
                    variant={actionType === "BUY" ? "default" : "outline"}
                    className="h-10"
                    onClick={() => setActionType("BUY")}
                  >
                    <ShoppingCart className="h-4 w-4 mr-2" />
                    Compra Mercantil
                  </Button>
                  <Button
                    type="button"
                    variant={actionType === "TRANSFER" ? "default" : "outline"}
                    className="h-10"
                    disabled={validTransferBranches.length === 0}
                    onClick={() => setActionType("TRANSFER")}
                  >
                    <ArrowRightLeft className="h-4 w-4 mr-2" />
                    Transferência ({validTransferBranches.length})
                  </Button>
                </div>
                {actionType === "TRANSFER" && validTransferBranches.length === 0 && (
                  <p className="text-xs text-destructive mt-1">
                    Nenhuma outra filial da mesma empresa possui saldo elegível para transferência.
                  </p>
                )}
              </div>

              {actionType === "TRANSFER" && (
                <div className="space-y-1.5">
                  <Label>Filial de Origem (Mesma PJ)</Label>
                  <Select value={sourceBranchId} onValueChange={setSourceBranchId}>
                    <SelectTrigger>
                      <SelectValue placeholder="Selecione a filial de origem" />
                    </SelectTrigger>
                    <SelectContent>
                      {validTransferBranches.map((b) => (
                        <SelectItem key={b.branchId} value={b.branchId}>
                          {b.branchName} — Disponível: {b.availableQuantity} un (Sobra: {b.excessQuantity} un)
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>
              )}

              <div className="space-y-1.5">
                <Label>Quantidade a Repor</Label>
                <Input
                  type="number"
                  min="1"
                  step="any"
                  value={quantity}
                  onChange={(e) => setQuantity(Number(e.target.value))}
                />
                <p className="text-xs text-muted-foreground">
                  Sugerido pelo sistema: <strong>{item.suggestedQuantity} un</strong> (Lote mínimo: {item.minLotSize})
                </p>
              </div>

              <div className="space-y-1.5">
                <Label>Justificativa / Observações</Label>
                <Textarea
                  placeholder="Observação opcional gravada na decisão..."
                  rows={2}
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                />
              </div>

              <div className="pt-2">
                <Button
                  type="button"
                  variant="ghost"
                  className="text-xs text-muted-foreground hover:text-destructive p-0 h-auto"
                  onClick={() => setIsIgnoring(true)}
                >
                  Prefere não repor este item agora? Clique para ignorar com justificativa.
                </Button>
              </div>
            </>
          ) : (
            <div className="space-y-3">
              <div className="space-y-1.5">
                <Label>Motivo Obrigatório</Label>
                <Textarea
                  placeholder="Ex: Produto descontinuado pela fabricante, troca de fornecedor em andamento..."
                  rows={3}
                  value={ignoreReason}
                  onChange={(e) => setIgnoreReason(e.target.value)}
                />
              </div>
              <Button
                type="button"
                variant="ghost"
                className="text-xs text-muted-foreground p-0 h-auto"
                onClick={() => setIsIgnoring(false)}
              >
                ← Voltar para aprovação
              </Button>
            </div>
          )}
        </div>

        <DialogFooter className="px-6 py-3 border-t bg-muted/10">
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            Cancelar
          </Button>
          <Button
            variant={isIgnoring ? "destructive" : "default"}
            disabled={submitting}
            onClick={handleConfirm}
          >
            {submitting
              ? "Processando..."
              : isIgnoring
              ? "Confirmar e Ignorar"
              : actionType === "TRANSFER"
              ? "Gerar Solicitação de Transferência"
              : "Gerar Pedido de Compra"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
