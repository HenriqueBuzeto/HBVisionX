"use client";

import * as React from "react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";

interface DiscountApprovalModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onApprove: (data: {
    managerIdentifier: string;
    password: string;
    reason: string;
  }) => Promise<void>;
  onReject: (data: {
    managerIdentifier: string;
    password: string;
    reason: string;
  }) => Promise<void>;
  discountInfo: {
    value?: number | null;
    percentage?: number | null;
    ruleOrigin?: string;
    discountType?: string;
  };
  isLoading?: boolean;
}

export function DiscountApprovalModal({
  open,
  onOpenChange,
  onApprove,
  onReject,
  discountInfo,
  isLoading = false,
}: DiscountApprovalModalProps) {
  const [managerIdentifier, setManagerIdentifier] = React.useState("");
  const [password, setPassword] = React.useState("");
  const [reason, setReason] = React.useState("");
  const [error, setError] = React.useState<string | null>(null);

  const handleApprove = async () => {
    if (!managerIdentifier.trim() || !password.trim() || !reason.trim()) {
      setError("Todos os campos são obrigatórios.");
      return;
    }

    setError(null);
    try {
      await onApprove({
        managerIdentifier: managerIdentifier.trim(),
        password: password.trim(),
        reason: reason.trim(),
      });
      // Reset form on success
      setManagerIdentifier("");
      setPassword("");
      setReason("");
      onOpenChange(false);
    } catch (err: any) {
      setError(err?.message || "Erro ao aprovar desconto.");
    }
  };

  const handleReject = async () => {
    if (!managerIdentifier.trim() || !password.trim() || !reason.trim()) {
      setError("Todos os campos são obrigatórios.");
      return;
    }

    setError(null);
    try {
      await onReject({
        managerIdentifier: managerIdentifier.trim(),
        password: password.trim(),
        reason: reason.trim(),
      });
      // Reset form on success
      setManagerIdentifier("");
      setPassword("");
      setReason("");
      onOpenChange(false);
    } catch (err: any) {
      setError(err?.message || "Erro ao reprovar desconto.");
    }
  };

  const handleClose = () => {
    setManagerIdentifier("");
    setPassword("");
    setReason("");
    setError(null);
    onOpenChange(false);
  };

  const formatDiscountValue = () => {
    if (discountInfo.percentage !== null && discountInfo.percentage !== undefined) {
      return `${discountInfo.percentage}%`;
    }
    if (discountInfo.value !== null && discountInfo.value !== undefined) {
      return `R$ ${discountInfo.value.toFixed(2)}`;
    }
    return "-";
  };

  return (
    <Dialog open={open} onOpenChange={handleClose}>
      <DialogContent className="sm:max-w-[500px]">
        <DialogHeader>
          <DialogTitle>Aprovação de Desconto</DialogTitle>
          <DialogDescription>
            Este desconto requer aprovação de um gerente. Informe as credenciais para continuar.
          </DialogDescription>
        </DialogHeader>

        <div className="grid gap-4 py-4">
          {/* Discount Info */}
          <div className="bg-muted p-4 rounded-lg">
            <h4 className="font-medium mb-2">Resumo do Desconto</h4>
            <div className="grid grid-cols-2 gap-2 text-sm">
              <div>
                <span className="text-muted-foreground">Valor:</span>
                <span className="ml-2 font-medium">{formatDiscountValue()}</span>
              </div>
              <div>
                <span className="text-muted-foreground">Tipo:</span>
                <span className="ml-2 font-medium">{discountInfo.discountType || "-"}</span>
              </div>
              <div className="col-span-2">
                <span className="text-muted-foreground">Origem da Regra:</span>
                <span className="ml-2 font-medium">{discountInfo.ruleOrigin || "-"}</span>
              </div>
            </div>
          </div>

          {/* Manager Credentials */}
          <div className="grid gap-2">
            <label htmlFor="manager-identifier" className="text-sm font-medium">
              Código Interno ou Email do Gerente *
            </label>
            <Input
              id="manager-identifier"
              placeholder="Digite o código ou email"
              value={managerIdentifier}
              onChange={(e) => setManagerIdentifier(e.target.value)}
              disabled={isLoading}
            />
          </div>

          <div className="grid gap-2">
            <label htmlFor="password" className="text-sm font-medium">
              Senha *
            </label>
            <Input
              id="password"
              type="password"
              placeholder="Digite a senha"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              disabled={isLoading}
            />
          </div>

          <div className="grid gap-2">
            <label htmlFor="reason" className="text-sm font-medium">
              Motivo *
            </label>
            <Textarea
              id="reason"
              placeholder="Informe o motivo da aprovação/reprovação"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              disabled={isLoading}
              rows={3}
            />
          </div>

          {error && (
            <div className="text-sm text-destructive bg-destructive/10 p-2 rounded">
              {error}
            </div>
          )}
        </div>

        <DialogFooter>
          <Button
            type="button"
            variant="outline"
            onClick={handleClose}
            disabled={isLoading}
          >
            Cancelar
          </Button>
          <Button
            type="button"
            variant="destructive"
            onClick={handleReject}
            disabled={isLoading}
          >
            Reprovar
          </Button>
          <Button
            type="button"
            onClick={handleApprove}
            disabled={isLoading}
          >
            {isLoading ? "Processando..." : "Aprovar"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
